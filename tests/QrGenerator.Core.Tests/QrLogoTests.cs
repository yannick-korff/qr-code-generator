namespace QrGenerator.Core.Tests;

public class QrLogoTests
{
    private static readonly byte[] SomeBytes = [1, 2, 3, 4, 5];

    [Theory]
    [InlineData("logo.png", "image/png", "image/png")]
    [InlineData("logo.svg", "", "image/svg+xml")]
    [InlineData("LOGO.JPG", "application/octet-stream", "image/jpeg")]
    [InlineData("logo.gif", "image/gif", "")]
    [InlineData("notes.txt", "text/plain", "")]
    public void TheTypeComesFromTheBrowserOrFromTheExtension(string fileName, string reportedType, string expected)
    {
        Assert.Equal(expected, QrLogo.ContentTypeOf(fileName, reportedType));
    }

    [Theory]
    [InlineData("image/png", 1000, LogoProblem.None)]
    [InlineData("image/gif", 1000, LogoProblem.UnsupportedType)]
    [InlineData("image/png", 0, LogoProblem.Empty)]
    [InlineData("image/png", QrLogo.MaximumBytes + 1, LogoProblem.TooLarge)]
    public void OnlySmallImagesOfKnownTypesAreAccepted(string contentType, long byteCount, LogoProblem expected)
    {
        Assert.Equal(expected, QrLogo.Check(contentType, byteCount));
    }

    [Fact]
    public void ALogoThatIsNotAcceptedCannotBeCreated()
    {
        Assert.Throws<ArgumentException>(() => QrLogo.Create("text/html", SomeBytes));
    }

    [Fact]
    public void TheLogoIsKeptAsDataUri()
    {
        QrLogo logo = QrLogo.Create("image/png", SomeBytes);

        Assert.Equal("data:image/png;base64,AQIDBAU=", logo.DataUri);
        Assert.Equal(logo.DataUri, QrLogo.FromDataUri(logo.DataUri)!.DataUri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("image/png;base64,AQIDBAU=")]
    [InlineData("data:image/png;base64,not base64!")]
    [InlineData("data:text/html;base64,AQIDBAU=")]
    [InlineData("data:image/png,AQIDBAU=")]
    public void AStoredValueThatIsNotAnAcceptedImageIsIgnored(string? dataUri)
    {
        Assert.Null(QrLogo.FromDataUri(dataUri));
    }
}
