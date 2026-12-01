namespace CustomerImport.Application.Models;

public record CustomerRow(
    string? CustomerId,
    string? FirstName,
    string? LastName,
    string? NationalId,
    string? Email,
    string? Phone,
    string? BirthDate,
    string? CreatedDate);

public record ParsedRow(int RowNumber, CustomerRow Data, string RawData);