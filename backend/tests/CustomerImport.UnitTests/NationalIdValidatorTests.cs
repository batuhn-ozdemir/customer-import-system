using CustomerImport.Application.Validation;

namespace CustomerImport.UnitTests;

public class NationalIdValidatorTests
{
    [Theory]
    [InlineData("10000000146")]
    [InlineData("11111111110")]
    public void Valid_ids_pass(string id)
        => Assert.True(NationalIdValidator.IsValid(id));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123")]
    [InlineData("1000000014")]      // 10 hane
    [InlineData("100000001460")]    // 12 hane
    [InlineData("1000000014a")]     // rakam olmayan karakter
    [InlineData("01234567890")]     // 0 ile başlayamaz
    [InlineData("12345678901")]     // 10. hane tutmuyor
    [InlineData("10000000147")]     // 11. hane tutmuyor
    public void Invalid_ids_fail(string? id)
        => Assert.False(NationalIdValidator.IsValid(id));
}