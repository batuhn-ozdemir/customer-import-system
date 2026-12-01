namespace CustomerImport.Domain.Entities;

public class Customer
{
    public long Id { get; set; }
    public string CustomerNumber { get; set; } = string.Empty;  // CSV'deki "Customer ID"
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public DateTime CreatedDate { get; set; }

    public Guid ImportJobId { get; set; }
    public DateTime ImportedAt { get; set; }
}