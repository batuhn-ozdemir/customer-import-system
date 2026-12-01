using System.Threading.Channels;
using CustomerImport.Application.Abstractions;

namespace CustomerImport.Infrastructure.Queue;

public class ImportQueue : IImportQueue
{
    // Kanalda sadece Guid taşıdığımız için unbounded sorun olmaz
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public ValueTask EnqueueAsync(Guid jobId, CancellationToken ct = default)
        => _channel.Writer.WriteAsync(jobId, ct);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct)
        => _channel.Reader.ReadAllAsync(ct);
}