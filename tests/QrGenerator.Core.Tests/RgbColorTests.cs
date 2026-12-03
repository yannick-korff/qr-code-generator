namespace QrGenerator.Core.Tests;

public class RgbColorTests
{
    [Theory]
    [InlineData("#1a2B3c")]
    [InlineData("1a2b3c")]
    [InlineData(" #1A2B3C ")]
    public void AColorIsReadWithOrWithoutHash(string text)
    {
        Assert.True(RgbColor.TryParse(text, out RgbColor color));
        Assert.Equal(new RgbColor(0x1a, 0x2b, 0x3c), color);
        Assert.Equal("#1a2b3c", color.ToHex());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#fff")]
    [InlineData("#12345g")]
    [InlineData("red")]
    public void AnInvalidColorIsRejected(string? text)
    {
        Assert.False(RgbColor.TryParse(text, out _));
    }

    [Fact]
    public void BlackOnWhiteHasTheHighestContrast()
    {
        Assert.Equal(21, RgbColor.ContrastRatio(RgbColor.Black, RgbColor.White), precision: 6);
        Assert.Equal(1, RgbColor.ContrastRatio(RgbColor.White, RgbColor.White), precision: 6);
    }
}
