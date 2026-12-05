using Coaching.Domain.Common;

namespace Coaching.UnitTests.Common;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("9876543210", "9876543210")]
    [InlineData("+91 98765-43210", "9876543210")]
    [InlineData("919876543210", "9876543210")]
    [InlineData("09876543210", "9876543210")]
    [InlineData(" 6000000000 ", "6000000000")]
    public void Normalizes_valid_numbers(string input, string expected) =>
        Assert.Equal(expected, PhoneNumber.TryNormalize(input));

    [Theory]
    [InlineData("5876543210")]   // 6-9 se shuru nahi
    [InlineData("98765")]        // chhota
    [InlineData("98765432101")]  // 11 digit, 0 se shuru nahi
    [InlineData("abcdefghij")]
    [InlineData("")]
    [InlineData(null)]
    public void Rejects_invalid_numbers(string? input) =>
        Assert.Null(PhoneNumber.TryNormalize(input));
}
