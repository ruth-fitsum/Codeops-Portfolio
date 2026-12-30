using System.Threading.Channels;

namespace Day18MiniProject.Queue;

public sealed class BoundedWorkQueue<T>
{
    private readonly Channel<T> _channel;

    public BoundedWorkQueue(int capacity = 512)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        };
        _channel = Channel.CreateBounded<T>(options);
    }

    public ChannelReader<T> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(T item, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(item, cancellationToken);
}
