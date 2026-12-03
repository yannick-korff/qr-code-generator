namespace QrGenerator.Core.Tests;

public class QrContentTests
{
    [Fact]
    public void ThePayloadComesFromTheSelectedKind()
    {
        var content = new QrContent { Text = "hello" };
        content.Wifi.Name = "Home";
        content.Contact.FirstName = "Max";

        Assert.Equal("hello", content.ToPayload());

        content.Type = ContentType.Wifi;
        Assert.StartsWith("WIFI:", content.ToPayload());

        content.Type = ContentType.Contact;
        Assert.StartsWith("BEGIN:VCARD", content.ToPayload());
    }

    [Fact]
    public void SwitchingTheKindKeepsTheOtherInputs()
    {
        var content = new QrContent { Text = "hello" };

        content.Type = ContentType.Wifi;
        Assert.True(content.IsEmpty);

        content.Type = ContentType.Text;
        Assert.False(content.IsEmpty);
        Assert.Equal("hello", content.ToPayload());
    }
}
