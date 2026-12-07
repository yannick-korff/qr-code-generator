namespace QrGenerator.Core.Tests;

public class OutputFileNameTests
{
    private static string NameFor(Action<QrContent> fill)
    {
        var content = new QrContent { Type = ContentType.Text };
        fill(content);
        return OutputFileName.For(content);
    }

    [Fact]
    public void EveryKindIsNamedAfterItsMainInput()
    {
        Assert.Equal("text-Hello-world", NameFor(content => content.Text = "Hello world"));
        Assert.Equal("text-httpsexample.com", NameFor(content => content.Text = "https://example.com"));

        Assert.Equal("link-example.com", NameFor(content =>
        {
            content.Type = ContentType.Link;
            content.Link.Address = "example.com/a/long/path?x=1";
        }));

        Assert.Equal("wifi-Home-Net", NameFor(content =>
        {
            content.Type = ContentType.Wifi;
            content.Wifi.Name = "Home Net";
        }));

        Assert.Equal("contact-Erika-Mustermann", NameFor(content =>
        {
            content.Type = ContentType.Contact;
            content.Contact[ContactField.FirstName] = "Erika";
            content.Contact[ContactField.LastName] = "Mustermann";
        }));

        Assert.Equal("email-info@example.com", NameFor(content =>
        {
            content.Type = ContentType.Email;
            content.Email.Address = "info@example.com";
        }));

        Assert.Equal("phone-+4930123456", NameFor(content =>
        {
            content.Type = ContentType.Phone;
            content.Phone.Number = "+49 (30) 123456";
        }));

        Assert.Equal("location--33.85-151.21", NameFor(content =>
        {
            content.Type = ContentType.Location;
            content.Location.Latitude = "-33.85";
            content.Location.Longitude = "151.21";
        }));
    }

    [Fact]
    public void CharactersThatWindowsForbidsAreRemoved()
    {
        Assert.Equal("text-ab-c-d", NameFor(content => content.Text = "a<b>: c/\\|?*\"\n d"));
    }

    [Fact]
    public void ALongNameIsShortenedWithoutCuttingAnEmoji()
    {
        string name = NameFor(content => content.Text = new string('x', 54) + "🙂🙂🙂");

        Assert.Equal("text-" + new string('x', 54), name);
    }

    [Fact]
    public void ANameDoesNotEndWithADotOrADash()
    {
        Assert.Equal("text-end", NameFor(content => content.Text = "end... "));
    }

    [Fact]
    public void ATextWithoutUsableCharactersIsNamedAfterItsKind()
    {
        Assert.Equal("text", NameFor(content => content.Text = "???"));
    }
}
