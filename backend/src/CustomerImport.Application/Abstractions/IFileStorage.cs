namespace CustomerImport.Application.Abstractions;

public interface IFileStorage
{
    Task<string> SaveAsync(Guid jobId, Stream content, CancellationToken ct);

    Stream OpenRead(string path);
}