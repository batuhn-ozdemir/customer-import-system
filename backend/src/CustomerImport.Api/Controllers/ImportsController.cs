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

    public ImportsController(ImportService importService)
    {
        _importService = importService;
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
}