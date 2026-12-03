namespace QrGenerator.Core.Tests;

public class WebLinkTests
{
    [Theory]
    [InlineData("example.com", "https://example.com")]
    [InlineData("  www.example.com/page  ", "https://www.example.com/page")]
    [InlineData("https://example.com", "https://example.com")]
    [InlineData("http://intranet", "http://intranet")]
    [InlineData("example.com/my page", "https://example.com/my%20page")]
    public void HttpsIsAddedIfItIsMissing(string address, string expected)
    {
        var link = new WebLink { Address = address };

        Assert.True(link.IsValid);
        Assert.Equal(expected, link.ToPayload());
    }

    [Theory]
    [InlineData("example .com")]
    [InlineData("https://")]
    [InlineData("example.com:port")]
    public void AnAddressThatCannotBeOpenedIsInvalid(string address)
    {
        Assert.False(new WebLink { Address = address }.IsValid);
    }

    [Fact]
    public void AScannerReadsTheCompleteAddress()
    {
        string payload = new WebLink { Address = "example.com/a page?x=1" }.ToPayload();

        Assert.Equal("https://example.com/a%20page?x=1", QrReader.Read(QrSymbol.TryEncode(payload, ErrorCorrection.M)!));
    }
}
