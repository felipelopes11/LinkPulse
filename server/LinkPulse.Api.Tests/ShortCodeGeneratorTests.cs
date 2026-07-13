using LinkPulse.Api.Services;

namespace LinkPulse.Api.Tests;

public class ShortCodeGeneratorTests
{
    [Fact]
    public void Generate_ReturnsCodeWithDefaultLength()
    {
        var code = ShortCodeGenerator.Generate();

        Assert.Equal(ShortCodeGenerator.DefaultLength, code.Length);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(10)]
    [InlineData(32)]
    public void Generate_ReturnsCodeWithRequestedLength(int length)
    {
        var code = ShortCodeGenerator.Generate(length);

        Assert.Equal(length, code.Length);
    }

    [Fact]
    public void Generate_ThrowsForNonPositiveLength()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ShortCodeGenerator.Generate(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShortCodeGenerator.Generate(-1));
    }

    [Fact]
    public void Generate_OnlyUsesBase62Alphabet()
    {
        const string alphabet = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

        var code = ShortCodeGenerator.Generate(64);

        Assert.All(code, c => Assert.Contains(c, alphabet));
    }

    [Fact]
    public void Generate_ProducesDifferentCodesAcrossCalls()
    {
        // With a 6-character base62 alphabet the collision probability across
        // a small sample is negligible, so distinct output is a reasonable
        // sanity check that randomness is actually being used.
        var codes = Enumerable.Range(0, 200)
            .Select(_ => ShortCodeGenerator.Generate())
            .ToHashSet();

        Assert.True(codes.Count > 190, "Expected the vast majority of generated codes to be unique.");
    }

    [Theory]
    [InlineData("abc123", true)]
    [InlineData("ABCDEF", true)]
    [InlineData("a-b_c1", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("com espaço", false)]
    public void IsValidCode_ValidatesAgainstAlphabet(string? code, bool expected)
    {
        Assert.Equal(expected, ShortCodeGenerator.IsValidCode(code));
    }
}
