using System.Globalization;
using System.Text.RegularExpressions;
using CustomerImport.Application.Models;
using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Validation;

public record ValidationResult(Customer? Customer, IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

public class RowValidator
{
    private static readonly Regex EmailRegex =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd.MM.yyyy", "dd/MM/yyyy" };

    public ValidationResult Validate(CustomerRow row)
    {
        var errors = new List<string>();

        var customerNumber = Clean(row.CustomerId);
        var firstName = Clean(row.FirstName);
        var lastName = Clean(row.LastName);
        var nationalId = Clean(row.NationalId);
        var email = Clean(row.Email);

        // Zorunlu alan + uzunluk kontrolleri (uzunluklar DB kolonlarıyla aynı)
        CheckText(errors, "Customer ID", customerNumber, 50);
        CheckText(errors, "First Name", firstName, 100);
        CheckText(errors, "Last Name", lastName, 100);

        if (nationalId.Length == 0)
            errors.Add("National ID boş olamaz.");
        else if (!NationalIdValidator.IsValid(nationalId))
            errors.Add("National ID geçersiz (11 haneli ve T.C. kimlik algoritmasına uygun olmalı).");

        if (email.Length == 0)
            errors.Add("Email boş olamaz.");
        else if (email.Length > 200 || !EmailRegex.IsMatch(email))
            errors.Add("Email formatı geçersiz.");

        var phone = NormalizePhone(row.Phone);
        if (string.IsNullOrWhiteSpace(row.Phone))
            errors.Add("Phone boş olamaz.");
        else if (phone is null)
            errors.Add("Phone geçersiz (10 haneli Türkiye numarası olmalı).");

        var today = DateTime.UtcNow.Date;

        var birthDate = ParseDate(row.BirthDate);
        if (string.IsNullOrWhiteSpace(row.BirthDate))
            errors.Add("Birth Date boş olamaz.");
        else if (birthDate is null)
            errors.Add("Birth Date formatı geçersiz (yyyy-MM-dd, dd.MM.yyyy veya dd/MM/yyyy).");
        else if (birthDate > today || birthDate < new DateTime(1900, 1, 1))
            errors.Add("Birth Date mantıksız bir tarih.");

        var createdDate = ParseDate(row.CreatedDate);
        if (string.IsNullOrWhiteSpace(row.CreatedDate))
            errors.Add("Created Date boş olamaz.");
        else if (createdDate is null)
            errors.Add("Created Date formatı geçersiz (yyyy-MM-dd, dd.MM.yyyy veya dd/MM/yyyy).");
        else if (createdDate > today.AddDays(1))
            errors.Add("Created Date gelecekte olamaz.");

        if (errors.Count > 0)
            return new ValidationResult(null, errors);

        var customer = new Customer
        {
            CustomerNumber = customerNumber,
            FirstName = firstName,
            LastName = lastName,
            NationalId = nationalId,
            Email = email,
            Phone = phone!,
            BirthDate = birthDate!.Value,
            CreatedDate = createdDate!.Value
        };

        return new ValidationResult(customer, errors);
    }

    private static string Clean(string? s) => (s ?? string.Empty).Trim();

    private static void CheckText(List<string> errors, string field, string value, int max)
    {
        if (value.Length == 0) errors.Add($"{field} boş olamaz.");
        else if (value.Length > max) errors.Add($"{field} en fazla {max} karakter olabilir.");
    }

    // 5551112233, 05551112233, +90 555 111 22 33 -> hepsi 5551112233
    private static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var digits = new string(raw.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length == 12 && digits.StartsWith("90")) digits = digits[2..];
        else if (digits.Length == 11 && digits.StartsWith('0')) digits = digits[1..];

        return digits.Length == 10 ? digits : null;
    }

    // Npgsql timestamptz için Kind=Utc zorunlu, yoksa insert sırasında hata verir
    private static DateTime? ParseDate(string? raw)
    {
        if (DateTime.TryParseExact(raw?.Trim(), DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            return DateTime.SpecifyKind(date, DateTimeKind.Utc);

        return null;
    }
}