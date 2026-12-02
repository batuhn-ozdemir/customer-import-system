using CustomerImport.Application.Dtos;
using CustomerImport.Application.Exceptions;
using CustomerImport.Application.Services;
using CustomerImport.Domain.Enums;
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

    [HttpGet("{id:guid}/errors")]
    public async Task<IActionResult> GetErrors(
    Guid id,
    [FromQuery] ImportErrorType? type,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 50,
    CancellationToken ct = default)
    {
        if (await _queryService.GetAsync(id, ct) is null)
            return NotFound(new { error = "İşlem bulunamadı." });

        return Ok(await _queryService.GetErrorsAsync(id, type, page, pageSize, ct));
    }

    [HttpGet("{id:guid}/errors/export")]
    public async Task<IActionResult> ExportErrors(Guid id, CancellationToken ct)
    {
        if (await _queryService.GetAsync(id, ct) is null)
            return NotFound(new { error = "İşlem bulunamadı." });

        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=\"import-{id}-errors.csv\"";

        // dosya belleğe alınmadan doğrudan response'a akıyor
        await _queryService.WriteErrorReportAsync(id, Response.Body, ct);
        return new EmptyResult();
    }
}