using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Exceptions;
using CustomerImport.Application.Services;
using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace CustomerImport.UnitTests;

public class ImportServiceTests
{
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly IImportJobRepository _repo = Substitute.For<IImportJobRepository>();
    private readonly IImportQueue _queue = Substitute.For<IImportQueue>();

    private ImportService CreateService()
    {
        _storage.SaveAsync(Arg.Any<Guid>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns("uploads/fake.csv");

        return new ImportService(_storage, _repo, _queue, NullLogger<ImportService>.Instance);
    }

    [Fact]
    public async Task Empty_file_is_rejected()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidFileException>(
            () => service.UploadAsync("a.csv", 0, new MemoryStream(), CancellationToken.None));

        await _repo.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task File_over_the_size_limit_is_rejected()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidFileException>(
            () => service.UploadAsync("a.csv", ImportService.MaxFileSizeBytes + 1, new MemoryStream(), CancellationToken.None));
    }

    [Theory]
    [InlineData("data.txt")]
    [InlineData("data.csv.exe")]
    [InlineData("data")]
    public async Task Non_csv_extension_is_rejected(string fileName)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidFileException>(
            () => service.UploadAsync(fileName, 10, new MemoryStream(new byte[10]), CancellationToken.None));

        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default, default!, default);
    }

    [Fact]
    public async Task Valid_upload_creates_pending_job_and_enqueues_it()
    {
        var service = CreateService();

        var dto = await service.UploadAsync("customers.CSV", 100, new MemoryStream(new byte[100]), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal("Pending", dto.Status);
        Assert.Equal("customers.CSV", dto.FileName);

        await _repo.Received(1).AddAsync(
            Arg.Is<ImportJob>(j => j.Id == dto.Id && j.Status == ImportStatus.Pending),
            Arg.Any<CancellationToken>());
        await _queue.Received(1).EnqueueAsync(dto.Id, Arg.Any<CancellationToken>());
    }
}