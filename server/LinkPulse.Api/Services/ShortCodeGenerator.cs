using System.Security.Cryptography;

namespace LinkPulse.Api.Services;

/// <summary>
/// Generates random, URL-safe short codes encoded in base62 (0-9, a-z, A-Z).
/// </summary>
public static class ShortCodeGenerator
{
    private const string Alphabet = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public const int DefaultLength = 6;

    /// <summary>
    /// Generates a cryptographically random base62 string of the given length.
    /// </summary>
    /// <param name="length">Number of characters to generate. Must be greater than zero.</param>
    public static string Generate(int length = DefaultLength)
    {
        if (length <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Length must be greater than zero.");
        }

        Span<char> buffer = length <= 64 ? stackalloc char[length] : new char[length];

        for (var i = 0; i < length; i++)
        {
            var index = RandomNumberGenerator.GetInt32(Alphabet.Length);
            buffer[i] = Alphabet[index];
        }

        return new string(buffer);
    }

    /// <summary>
    /// Returns true if the given string only contains characters from the base62 alphabet.
    /// </summary>
    public static bool IsValidCode(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return false;
        }

        foreach (var c in code)
        {
            if (Alphabet.IndexOf(c) < 0)
            {
                return false;
            }
        }

        return true;
    }
}
