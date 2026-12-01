namespace CustomerImport.Application.Abstractions;

public interface IImportProcessor
{
    Task ProcessAsync(Guid jobId, CancellationToken ct);
}