namespace QrGenerator.Core.Tests;

public class QrContentTests
{
    [Fact]
    public void ThePayloadComesFromTheSelectedKind()
    {
        var content = new QrContent { Type = ContentType.Text, Text = "hello" };
        content.Wifi.Name = "Home";
        content.Contact[ContactField.FirstName] = "Max";

        Assert.Equal("hello", content.ToPayload());

        content.Type = ContentType.Wifi;
        Assert.StartsWith("WIFI:", content.ToPayload());

        content.Link.Address = "example.com";
        content.Type = ContentType.Link;
        Assert.Equal("https://example.com", content.ToPayload());

        content.Type = ContentType.Contact;
        Assert.StartsWith("BEGIN:VCARD", content.ToPayload());
    }

    [Fact]
    public void ALinkIsTheDefault()
    {
        Assert.Equal(ContentType.Link, new QrContent().Type);
    }

    [Fact]
    public void SwitchingTheKindKeepsTheOtherInputs()
    {
        var content = new QrContent { Type = ContentType.Text, Text = "hello" };

        content.Type = ContentType.Wifi;
        Assert.True(content.IsEmpty);

        content.Type = ContentType.Text;
        Assert.False(content.IsEmpty);
        Assert.Equal("hello", content.ToPayload());
    }
}
