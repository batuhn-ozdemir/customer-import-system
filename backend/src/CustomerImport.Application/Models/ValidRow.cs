using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Models;

public record ValidRow(int RowNumber, Customer Customer, string RawData);

public record BulkInsertResult(int Inserted, IReadOnlyList<ValidRow> Duplicates);