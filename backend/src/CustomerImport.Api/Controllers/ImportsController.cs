using CustomerImport.Application.Dtos;
using CustomerImport.Application.Exceptions;
using CustomerImport.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerImport.Api.Controllers;

[ApiController]
[Route("api/imports")]
public class ImportsController : ControllerBase
{
    // 210 mb for per request
    private const long MaxRequestSize = 210L * 1024 * 1024;

    private readonly ImportService _importService;
    private readonly ImportQueryService _queryService;

    public ImportsController(ImportService importService, ImportQueryService queryService)
    {
        _importService = importService;
        _queryService = queryService;
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<ActionResult<ImportJobDto>> Upload(IFormFile file, CancellationToken ct)
    {
        try
        {
            await using var stream = file.OpenReadStream();
            var job = await _importService.UploadAsync(file.FileName, file.Length, stream, ct);

            // işlem arka planda yapılacak, o yüzden 200 değil 202
            return Accepted(job);
        }
        catch (InvalidFileException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ImportJobDto>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _queryService.ListAsync(page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ImportJobDto>> GetById(Guid id, CancellationToken ct)
    {
        var job = await _queryService.GetAsync(id, ct);
        return job is null ? NotFound(new { error = "İşlem bulunamadı." }) : Ok(job);
    }
}