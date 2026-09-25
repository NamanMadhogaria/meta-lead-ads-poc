import React, { useEffect, useState } from 'react';
import { FlatList, StyleSheet, Text, View } from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import EventSource from 'react-native-sse';

type Lead = { id: string; name: string; email: string; phone?: string; createdAt: string; source: string };
const API_BASE_URL = 'http://192.168.1.8:5075';

export default function App() {
  const [leads, setLeads] = useState<Lead[]>([]);
  useEffect(() => {
    fetch(`${API_BASE_URL}/api/leads`).then(response => response.json()).then(setLeads).catch(console.error);
    const events = new EventSource(`${API_BASE_URL}/api/leads/stream`);
    events.addEventListener('lead', event => {
      if (!event.data) return;
      const lead = JSON.parse(event.data) as Lead;
      setLeads(current => [lead, ...current.filter(item => item.id !== lead.id)]);
    });
    events.addEventListener('error', console.error);
    return () => events.close();
  }, []);
  return (
    <SafeAreaProvider>
      <SafeAreaView style={styles.container}>
        <Text style={styles.title}>Incoming leads</Text>
        <Text style={styles.subtitle}>Listening for Meta Lead Ads submissions</Text>
        <FlatList data={leads} keyExtractor={item => item.id}
          ListEmptyComponent={<Text style={styles.empty}>No leads yet.</Text>}
          renderItem={({ item }) => <View style={styles.card}>
            <Text style={styles.name}>{item.name}</Text><Text>{item.email}</Text>
            {item.phone ? <Text>{item.phone}</Text> : null}
            <Text style={styles.meta}>{new Date(item.createdAt).toLocaleString()}</Text>
          </View>} />
      </SafeAreaView>
    </SafeAreaProvider>
  );
}
const styles = StyleSheet.create({
  container: { flex: 1, padding: 20, backgroundColor: '#f7f8fa' },
  title: { fontSize: 28, fontWeight: '700', marginTop: 12 },
  subtitle: { color: '#667085', marginBottom: 20 },
  empty: { color: '#667085', marginTop: 24 },
  card: { backgroundColor: 'white', padding: 16, borderRadius: 10, marginBottom: 10 },
  name: { fontSize: 17, fontWeight: '600', marginBottom: 4 },
  meta: { color: '#98a2b3', marginTop: 8, fontSize: 12 }
});
