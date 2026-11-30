using System.Threading.Channels;

namespace AidConnect.API.Services;

/// <summary>
/// In-process asynchronous event queue. Producers publish notification events;
/// the hosted background worker observes and processes them outside HTTP requests.
/// The bounded queue applies back-pressure rather than allowing unbounded memory use.
/// </summary>
public sealed class NotificationQueueService
{
    private readonly Channel<NotificationQueueItem> _queue =
        Channel.CreateBounded<NotificationQueueItem>(new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask QueueNotificationAsync(
        NotificationQueueItem item,
        CancellationToken cancellationToken = default) =>
        _queue.Writer.WriteAsync(item, cancellationToken);

    public IAsyncEnumerable<NotificationQueueItem> ReadAllAsync(CancellationToken cancellationToken) =>
        _queue.Reader.ReadAllAsync(cancellationToken);
}

public sealed class NotificationQueueItem
{
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string NotificationType { get; set; } = string.Empty;
}
