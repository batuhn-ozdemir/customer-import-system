using CustomerImport.Application.Models;
using CustomerImport.Application.Validation;

namespace CustomerImport.UnitTests;

public class RowValidatorTests
{
    private readonly RowValidator _validator = new();

    private static CustomerRow ValidRow() => new(
        "C1", "Ali", "Veli", "10000000146", "ali@test.com",
        "5551112233", "1990-01-01", "2024-01-01");

    public static TheoryData<CustomerRow, string> InvalidRows => new()
    {
        { ValidRow() with { CustomerId = "" }, "Customer ID" },
        { ValidRow() with { FirstName = null }, "First Name" },
        { ValidRow() with { FirstName = new string('a', 101) }, "First Name" },
        { ValidRow() with { LastName = "   " }, "Last Name" },
        { ValidRow() with { NationalId = "123" }, "National ID" },
        { ValidRow() with { NationalId = "" }, "National ID" },
        { ValidRow() with { Email = "ali-test.com" }, "Email" },
        { ValidRow() with { Email = "" }, "Email" },
        { ValidRow() with { Phone = "123" }, "Phone" },
        { ValidRow() with { Phone = null }, "Phone" },
        { ValidRow() with { BirthDate = "31.02.2024" }, "Birth Date" },
        { ValidRow() with { BirthDate = "2999-01-01" }, "Birth Date" },
        { ValidRow() with { BirthDate = "1800-01-01" }, "Birth Date" },
        { ValidRow() with { CreatedDate = "abc" }, "Created Date" },
        { ValidRow() with { CreatedDate = "2999-01-01" }, "Created Date" },
    };

    [Fact]
    public void Valid_row_returns_customer()
    {
        var result = _validator.Validate(ValidRow());

        Assert.True(result.IsValid);
        Assert.NotNull(result.Customer);
        Assert.Equal("C1", result.Customer.CustomerNumber);
        Assert.Equal("10000000146", result.Customer.NationalId);
        Assert.Equal(new DateTime(1990, 1, 1), result.Customer.BirthDate);
        Assert.Equal(DateTimeKind.Utc, result.Customer.BirthDate.Kind);
    }

    [Theory]
    [MemberData(nameof(InvalidRows))]
    public void Invalid_rows_are_rejected_with_a_message_about_the_field(CustomerRow row, string field)
    {
        var result = _validator.Validate(row);

        Assert.False(result.IsValid);
        Assert.Null(result.Customer);
        Assert.Contains(result.Errors, e => e.Contains(field));
    }

    [Fact]
    public void All_errors_of_a_row_are_reported_together()
    {
        var row = ValidRow() with { FirstName = "", Email = "yanlis" };

        var result = _validator.Validate(row);

        Assert.Equal(2, result.Errors.Count);
    }

    [Theory]
    [InlineData("5551112233")]
    [InlineData("05551112233")]
    [InlineData("+90 555 111 22 33")]
    [InlineData("0 (555) 111 22 33")]
    public void Phone_numbers_are_normalized_to_ten_digits(string phone)
    {
        var result = _validator.Validate(ValidRow() with { Phone = phone });

        Assert.True(result.IsValid);
        Assert.Equal("5551112233", result.Customer!.Phone);
    }

    [Theory]
    [InlineData("1985-03-15")]
    [InlineData("15.03.1985")]
    [InlineData("15/03/1985")]
    public void Supported_date_formats_are_parsed(string date)
    {
        var result = _validator.Validate(ValidRow() with { BirthDate = date });

        Assert.True(result.IsValid);
        Assert.Equal(new DateTime(1985, 3, 15), result.Customer!.BirthDate);
    }

    [Fact]
    public void Whitespace_around_values_is_trimmed()
    {
        var result = _validator.Validate(ValidRow() with { FirstName = "  Ali  ", Email = " ali@test.com " });

        Assert.True(result.IsValid);
        Assert.Equal("Ali", result.Customer!.FirstName);
        Assert.Equal("ali@test.com", result.Customer.Email);
    }
}