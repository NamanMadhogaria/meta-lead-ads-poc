using System.Threading.Channels;

namespace MetaLeadAdsPoc.Services;

public sealed class ClientConnection
{
    private readonly Channel<string> channel = Channel.CreateUnbounded<string>();

    public Guid Id { get; } = Guid.NewGuid();

    public ChannelWriter<string> Writer => channel.Writer;

    public ChannelReader<string> Reader => channel.Reader;
}
