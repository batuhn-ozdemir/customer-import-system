using CustomerImport.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace CustomerImport.Infrastructure.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IConfiguration config)
    {
        _root = Path.GetFullPath(config["Storage:UploadPath"] ?? "uploads");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Guid jobId, Stream content, CancellationToken ct)
    {
        // kullanıcının verdiği dosya adını diske yazmıyoruz path traversal riskinden dolayı, guid kullanıyoruz
        var path = Path.Combine(_root, $"{jobId}.csv");

        await using var fs = new FileStream(
            path, FileMode.Create, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true);

        await content.CopyToAsync(fs, ct);
        return path;
    }

    public Stream OpenRead(string path)
    => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
        bufferSize: 81920, useAsync: true);
}