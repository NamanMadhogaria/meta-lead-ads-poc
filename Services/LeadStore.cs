using System.Collections.Concurrent;
using System.Text.Json;
using MetaLeadAdsPoc.Models;

namespace MetaLeadAdsPoc.Services;

public sealed class LeadStore
{
    private readonly ConcurrentDictionary<string, Lead> leads = new();
    private readonly ConcurrentDictionary<Guid, ClientConnection> clients = new();

    public IReadOnlyCollection<Lead> GetAll()
    {
        return leads.Values
            .OrderByDescending(lead => lead.CreatedAt)
            .ToArray();
    }

    public Lead Add(Lead lead)
    {
        if (leads.TryAdd(lead.Id, lead))
        {
            var message = JsonSerializer.Serialize(lead);

            foreach (var client in clients.Values)
            {
                client.Writer.TryWrite(message);
            }
        }

        return lead;
    }

    public ClientConnection Subscribe()
    {
        var client = new ClientConnection();
        clients[client.Id] = client;
        return client;
    }

    public void Unsubscribe(Guid id)
    {
        if (clients.TryRemove(id, out var client))
        {
            client.Writer.TryComplete();
        }
    }

    public async Task<int> ImportMetaPayloadAsync(
        JsonElement root,
        IHttpClientFactory httpClientFactory,
        string? pageAccessToken,
        CancellationToken cancellationToken)
    {
        var imported = 0;

        if (!root.TryGetProperty("entry", out var entries))
        {
            return imported;
        }
 
        foreach (var entry in entries.EnumerateArray())
        {
            var pageId = entry.TryGetProperty("id", out var page)
                ? page.GetString()
                : null;

            if (!entry.TryGetProperty("changes", out var changes))
            {
                continue;
            }

            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value) ||
                    !value.TryGetProperty("leadgen_id", out var id))
                {
                    continue;
                }

                var leadId = id.GetString();

                if (string.IsNullOrWhiteSpace(leadId))
                {
                    continue;
                }

                var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                if (value.TryGetProperty("field_data", out var fieldData))
                {
                    AddFields(fields, fieldData);
                }

                if (fields.Count == 0 && !string.IsNullOrWhiteSpace(pageAccessToken))
                {
                    await AddFieldsFromGraphApiAsync(
                        fields,
                        leadId,
                        pageAccessToken,
                        httpClientFactory,
                        cancellationToken);
                }

                var lead = new Lead(
                    leadId,
                    GetFirst(fields, "full_name", "name") ?? "Meta lead",
                    GetFirst(fields, "email", "email_address") ?? string.Empty,
                    GetFirst(fields, "phone_number", "phone"),
                    DateTimeOffset.UtcNow,
                    "meta-lead-ads",
                    pageId,
                    value.TryGetProperty("form_id", out var form)
                        ? form.GetString()
                        : null);

                var beforeCount = leads.Count;
                Add(lead);

                if (leads.Count > beforeCount)
                {
                    imported++;
                }
            }
        }

        return imported;
    }

    private static void AddFields(
        IDictionary<string, string> fields,
        JsonElement fieldData)
    {
        foreach (var field in fieldData.EnumerateArray())
        {
            if (field.TryGetProperty("name", out var name) &&
                field.TryGetProperty("values", out var values) &&
                values.GetArrayLength() > 0)
            {
                fields[name.GetString() ?? string.Empty] = values[0].GetString() ?? string.Empty;
            }
        }
    }

    private static async Task AddFieldsFromGraphApiAsync(
        IDictionary<string, string> fields,
        string leadId,
        string pageAccessToken,
        IHttpClientFactory httpClientFactory,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient();
        var url =
            $"https://graph.facebook.com/v20.0/{Uri.EscapeDataString(leadId)}" +
            $"?fields=field_data,created_time&access_token={Uri.EscapeDataString(pageAccessToken)}";

        using var response = await client.GetAsync(url, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (document.RootElement.TryGetProperty("field_data", out var fieldData))
        {
            AddFields(fields, fieldData);
        }
    }

    private static string? GetFirst(
        IReadOnlyDictionary<string, string> fields,
        params string[] keys)
    {
        return keys
            .Select(key => fields.TryGetValue(key, out var value) ? value : null)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }
}
