using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Dtos;

public record ImportErrorDto(long Id, int RowNumber, string ErrorType, string ErrorMessage, string? RawData)
{
    public static ImportErrorDto From(ImportError e) =>
        new(e.Id, e.RowNumber, e.ErrorType.ToString(), e.ErrorMessage, e.RawData);
}