using CustomerImport.Application.Dtos;
using CustomerImport.Domain.Entities;

namespace CustomerImport.UnitTests;

public class ImportJobDtoTests
{
    [Fact]
    public void Progress_is_the_percentage_of_processed_records()
    {
        var job = new ImportJob { TotalRecords = 1000, ProcessedRecords = 250 };

        Assert.Equal(25, ImportJobDto.From(job).ProgressPercent);
    }

    [Fact]
    public void Progress_is_zero_while_total_is_unknown()
    {
        var job = new ImportJob { TotalRecords = 0, ProcessedRecords = 0 };

        Assert.Equal(0, ImportJobDto.From(job).ProgressPercent);
    }

    [Fact]
    public void Duration_is_calculated_only_for_finished_jobs()
    {
        var start = DateTime.UtcNow;

        var running = new ImportJob { StartedAt = start };
        var finished = new ImportJob { StartedAt = start, CompletedAt = start.AddSeconds(90) };

        Assert.Null(ImportJobDto.From(running).DurationSeconds);
        Assert.Equal(90.0, ImportJobDto.From(finished).DurationSeconds);
    }
}