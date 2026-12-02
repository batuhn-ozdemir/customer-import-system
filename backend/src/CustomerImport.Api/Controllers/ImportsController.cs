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

    /// <summary>CSV dosyası yükler ve arka planda işlenmesi için kuyruğa alır.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    [ProducesResponseType(typeof(ImportJobDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new InvalidFileException("Dosya boş veya gönderilmedi.");

        await using var stream = file.OpenReadStream();
        var job = await _importService.UploadAsync(file.FileName, file.Length, stream, ct);

        // işlem arka planda yapılacak, o yüzden 200 değil 202
        return AcceptedAtAction(nameof(GetById), new { id = job.Id }, job);
    }

    /// <summary>Yüklenen dosyaların geçmişini sayfalı listeler (en yeni önce).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ImportJobDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ImportJobDto>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _queryService.ListAsync(page, pageSize, ct));

    /// <summary>Tek bir işlemin durumunu ve sayaçlarını döner.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ImportJobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ImportJobDto>> GetById(Guid id, CancellationToken ct)
    {
        var job = await _queryService.GetAsync(id, ct);
        return job is null ? JobNotFound() : Ok(job);
    }

    /// <summary>İşlemin hatalı ve mükerrer kayıtlarını listeler. type: Validation veya Duplicate.</summary>
    [HttpGet("{id:guid}/errors")]
    [ProducesResponseType(typeof(PagedResult<ImportErrorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetErrors(
        Guid id,
        [FromQuery] ImportErrorType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        if (await _queryService.GetAsync(id, ct) is null)
            return JobNotFound();

        return Ok(await _queryService.GetErrorsAsync(id, type, page, pageSize, ct));
    }

    /// <summary>Hata raporunu CSV olarak indirir.</summary>
    [HttpGet("{id:guid}/errors/export")]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportErrors(Guid id, CancellationToken ct)
    {
        if (await _queryService.GetAsync(id, ct) is null)
            return JobNotFound();

        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=\"import-{id}-errors.csv\"";

        // dosya belleğe alınmadan doğrudan response'a akıyor
        await _queryService.WriteErrorReportAsync(id, Response.Body, ct);
        return new EmptyResult();
    }

    private ObjectResult JobNotFound()
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "İşlem bulunamadı.");
}