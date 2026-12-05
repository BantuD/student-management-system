namespace Coaching.Domain.Common;

/// <summary>
/// Indian mobile number ko ek standard roop me laata hai: 10 digits, 6-9 se shuru.
///   "+91 98765-43210" -> "9876543210"
///   "09876543210"     -> "9876543210"
/// DB me hamesha isi roop me save hota hai, taaki login par match ho.
/// </summary>
public static class PhoneNumber
{
    public static string? TryNormalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var digits = new string(input.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal)) digits = digits[2..];
        else if (digits.Length == 11 && digits.StartsWith('0')) digits = digits[1..];

        return digits.Length == 10 && digits[0] is >= '6' and <= '9' ? digits : null;
    }

    public static string Normalize(string input) =>
        TryNormalize(input) ?? throw new ArgumentException("Invalid Indian mobile number.", nameof(input));
}
