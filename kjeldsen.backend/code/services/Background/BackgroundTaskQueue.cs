using System.Threading.Channels;

namespace kjeldsen.backend.code.services.Background;

public sealed class BackgroundTaskQueue : IBackgroundTaskQueue
{
    // Unbounded on purpose. A bounded queue that is full must either block the publish that is
    // queueing or drop the work, and the work is a cache purge: dropped, the frontend keeps
    // serving the old page until its TTL runs out, with nothing to say why. Items are small
    // closures and arrive at the speed editors publish.
    private readonly Channel<Func<CancellationToken, Task>> _queue =
        Channel.CreateUnbounded<Func<CancellationToken, Task>>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public void QueueBackgroundWorkItem(Func<CancellationToken, Task> workItem)
    {
        ArgumentNullException.ThrowIfNull(workItem);

        // Only a completed channel refuses a write, and nothing completes this one.
        if (!_queue.Writer.TryWrite(workItem))
            throw new InvalidOperationException("The background task queue is closed.");
    }

    public async ValueTask<Func<CancellationToken, Task>> DequeueAsync(CancellationToken cancellationToken)
        => await _queue.Reader.ReadAsync(cancellationToken);
}
