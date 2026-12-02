using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using CustomerImport.Application.Dtos;

namespace CustomerImport.IntegrationTests;

public class ImportsApiTests : IClassFixture<ApiFactory>
{
    private const string Header = "Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date";

    private const string ValidLine1 = "C1,Ali,Veli,10000000146,ali@test.com,5551112233,1990-01-01,2024-01-01";
    private const string ValidLine2 = "C2,Ayse,Kaya,11111111110,ayse@test.com,5324445566,1985-03-15,2023-06-10";

    private readonly HttpClient _client;

    public ImportsApiTests(ApiFactory factory)
    {
        factory.ResetDatabase();   // her test temiz veritabanıyla başlar
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Upload_of_non_csv_file_returns_400()
    {
        var response = await _client.PostAsync("/api/imports", Content("merhaba", "a.txt"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("csv", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Upload_without_file_field_returns_400()
    {
        var response = await _client.PostAsync("/api/imports", Content("x", "a.csv", field: "yanlis"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_job_returns_404()
    {
        var response = await _client.GetAsync($"/api/imports/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Valid_upload_returns_202_with_location_and_completes()
    {
        var response = await _client.PostAsync("/api/imports", Content($"{Header}\n{ValidLine1}\n{ValidLine2}\n"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var accepted = (await response.Content.ReadFromJsonAsync<ImportJobDto>())!;
        Assert.EndsWith($"/api/imports/{accepted.Id}", response.Headers.Location!.ToString());

        var job = await WaitUntilFinishedAsync(accepted.Id);

        Assert.Equal("Completed", job.Status);
        Assert.Equal(2, job.TotalRecords);
        Assert.Equal(2, job.SuccessCount);
        Assert.Equal(0, job.ErrorCount);
        Assert.Equal(0, job.DuplicateCount);
        Assert.NotNull(job.StartedAt);
        Assert.NotNull(job.CompletedAt);
    }

    [Fact]
    public async Task Invalid_and_duplicate_rows_are_reported_with_row_numbers()
    {
        var csv = $"{Header}\n" +
                  $"{ValidLine1}\n" +                                                                          // satır 2
                  $"{ValidLine2}\n" +                                                                          // satır 3
                  "C3,Can,Demir,10000000146,can@test.com,5551112233,1990-01-01,2024-01-01\n" +                 // satır 4: dosya içi mükerrer
                  "C4,Deniz,Arslan,11111111110,deniz-test.com,5551112233,1990-01-01,2024-01-01\n";             // satır 5: hatalı e-posta

        var job = await UploadAndWaitAsync(csv);

        Assert.Equal("PartiallyCompleted", job.Status);
        Assert.Equal(4, job.ProcessedRecords);
        Assert.Equal(2, job.SuccessCount);
        Assert.Equal(1, job.ErrorCount);
        Assert.Equal(1, job.DuplicateCount);

        var all = await GetErrorsAsync(job.Id);
        Assert.Equal(2, all.TotalCount);

        var duplicates = await GetErrorsAsync(job.Id, "Duplicate");
        var duplicate = Assert.Single(duplicates.Items);
        Assert.Equal(4, duplicate.RowNumber);

        var validation = await GetErrorsAsync(job.Id, "Validation");
        var invalid = Assert.Single(validation.Items);
        Assert.Equal(5, invalid.RowNumber);
        Assert.Contains("Email", invalid.ErrorMessage);
    }

    [Fact]
    public async Task Customers_already_in_database_are_reported_as_duplicates()
    {
        var first = await UploadAndWaitAsync($"{Header}\n{ValidLine1}\n");
        Assert.Equal("Completed", first.Status);

        var second = await UploadAndWaitAsync($"{Header}\n{ValidLine1}\n");

        Assert.Equal("Failed", second.Status);
        Assert.Equal(0, second.SuccessCount);
        Assert.Equal(1, second.DuplicateCount);
    }

    [Fact]
    public async Task File_with_wrong_header_fails_with_a_reason()
    {
        var job = await UploadAndWaitAsync("A,B,C\n1,2,3\n");

        Assert.Equal("Failed", job.Status);
        Assert.Contains("eksik kolon", job.FailureReason);
    }

    [Fact]
    public async Task Same_file_uploaded_concurrently_never_creates_duplicate_customers()
    {
        var csv = $"{Header}\n{ValidLine1}\n{ValidLine2}\n";

        var uploads = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => UploadAsync(csv)));
        var jobs = await Task.WhenAll(uploads.Select(u => WaitUntilFinishedAsync(u.Id)));

        // 2 benzersiz müşteri var: toplam 2 kez eklenmeli, kalan 6 satır mükerrer olmalı
        Assert.Equal(2, jobs.Sum(j => j.SuccessCount));
        Assert.Equal(6, jobs.Sum(j => j.DuplicateCount));
    }

    [Fact]
    public async Task Error_report_can_be_exported_as_csv()
    {
        var csv = $"{Header}\n{ValidLine1}\nC2,,Kaya,11111111110,ayse@test.com,5324445566,1985-03-15,2023-06-10\n";
        var job = await UploadAndWaitAsync(csv);

        var response = await _client.GetAsync($"/api/imports/{job.Id}/errors/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Row Number,Error Type,Error Message,Raw Data", body);
        Assert.Contains("First Name", body);
    }

    [Fact]
    public async Task Job_list_is_paged_and_newest_first()
    {
        var first = await UploadAndWaitAsync($"{Header}\n{ValidLine1}\n");
        var second = await UploadAndWaitAsync($"{Header}\n{ValidLine2}\n");

        var list = (await _client.GetFromJsonAsync<PagedResult<ImportJobDto>>("/api/imports?page=1&pageSize=10"))!;

        Assert.Equal(2, list.TotalCount);
        Assert.Equal(second.Id, list.Items[0].Id);
        Assert.Equal(first.Id, list.Items[1].Id);
    }

    // ---- yardımcılar ----

    private static MultipartFormDataContent Content(string csv, string fileName = "test.csv", string field = "file")
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");

        var form = new MultipartFormDataContent();
        form.Add(file, field, fileName);
        return form;
    }

    private async Task<ImportJobDto> UploadAsync(string csv)
    {
        var response = await _client.PostAsync("/api/imports", Content(csv));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ImportJobDto>())!;
    }

    private async Task<ImportJobDto> UploadAndWaitAsync(string csv)
    {
        var uploaded = await UploadAsync(csv);
        return await WaitUntilFinishedAsync(uploaded.Id);
    }

    private async Task<ImportJobDto> WaitUntilFinishedAsync(Guid id)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < deadline)
        {
            var job = (await _client.GetFromJsonAsync<ImportJobDto>($"/api/imports/{id}"))!;
            if (job.Status is not ("Pending" or "Processing"))
                return job;

            await Task.Delay(200);
        }

        throw new TimeoutException($"Job {id} 30 saniyede bitmedi.");
    }

    private async Task<PagedResult<ImportErrorDto>> GetErrorsAsync(Guid id, string? type = null)
    {
        var url = $"/api/imports/{id}/errors" + (type is null ? "" : $"?type={type}");
        return (await _client.GetFromJsonAsync<PagedResult<ImportErrorDto>>(url))!;
    }
}