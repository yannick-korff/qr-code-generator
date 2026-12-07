namespace QrGenerator.Web.Tests;

public class ShareLinkTests
{
    private const string Base = "https://yannick-korff.github.io/qr-code-generator/";

    [Fact]
    public void ATextLinkHoldsTheTextAndTheSettings()
    {
        var content = new QrContent { Type = ContentType.Text, Text = "Grüße & more" };
        var settings = new QrSettings
        {
            ErrorCorrection = ErrorCorrection.H,
            QuietZone = 2,
            Foreground = new RgbColor(0x12, 0x34, 0x56),
            PngWidth = 512,
        };

        string hash = ShareLink.CreateHash(content, settings);

        Assert.Equal("text?text=Gr%C3%BC%C3%9Fe%20%26%20more"
            + "&ecc=H&raise=1&zone=2&color=123456&background=ffffff&transparent=0&png=512&print=40&logoSize=20&logoBorder=1", hash);
    }

    [Fact]
    public void AWifiLinkGivesTheSameNetworkIncludingThePassword()
    {
        var original = new QrContent { Type = ContentType.Wifi };
        original.Wifi.Name = "Home#1";
        original.Wifi.Password = "p&ss?word";
        original.Wifi.Security = WifiSecurity.Wep;
        original.Wifi.IsHidden = true;

        var loaded = new QrContent();
        bool isLoaded = ShareLink.TryLoad(Base + "#" + ShareLink.CreateHash(original, new QrSettings()), loaded, new QrSettings());

        Assert.True(isLoaded);
        Assert.Equal(ContentType.Wifi, loaded.Type);
        Assert.Equal(original.Wifi.ToPayload(), loaded.Wifi.ToPayload());
    }

    [Fact]
    public void AnOpenNetworkSharesNoPasswordThatIsLeftInItsField()
    {
        var content = new QrContent { Type = ContentType.Wifi };
        content.Wifi.Name = "Cafe";
        content.Wifi.Password = "secret";
        content.Wifi.Security = WifiSecurity.None;

        string hash = ShareLink.CreateHash(content, new QrSettings());

        Assert.DoesNotContain("secret", hash);
        Assert.DoesNotContain("password", hash);
    }

    [Fact]
    public void AContactLinkGivesTheSameContact()
    {
        var original = new QrContent { Type = ContentType.Contact };
        foreach (ContactField field in ContactField.All)
        {
            original.Contact[field] = field.Label + " & ü";
        }

        original.Contact.AdditionalLines = "X-SOCIALPROFILE;TYPE=linkedin:https://example.com/erika\nCATEGORIES:work";

        var loaded = new QrContent();
        ShareLink.TryLoad(Base + "#" + ShareLink.CreateHash(original, new QrSettings()), loaded, new QrSettings());

        Assert.Equal(original.Contact.ToPayload(), loaded.Contact.ToPayload());
    }

    [Fact]
    public void AContactLinkOnlyHoldsTheFilledFields()
    {
        var content = new QrContent { Type = ContentType.Contact };
        content.Contact[ContactField.FirstName] = "Erika";

        string hash = ShareLink.CreateHash(content, new QrSettings());

        Assert.StartsWith("contact?firstName=Erika&ecc=", hash);
    }

    [Fact]
    public void AContactLinkOfTheFirstVersionStillWorks()
    {
        var loaded = new QrContent();

        ShareLink.TryLoad(Base + "#contact?firstName=Erika&phone=0123&email=erika%40example.com"
            + "&street=Hauptstra%C3%9Fe%201&postalCode=10115&city=Berlin&country=Germany", loaded, new QrSettings());

        Assert.Equal("0123", loaded.Contact[ContactField.Mobile]);
        Assert.Equal("erika@example.com", loaded.Contact[ContactField.WorkEmail]);
        Assert.Equal("Hauptstraße 1", loaded.Contact[ContactField.WorkStreet]);
        Assert.Equal("10115", loaded.Contact[ContactField.WorkPostalCode]);
        Assert.Equal("Berlin", loaded.Contact[ContactField.WorkCity]);
        Assert.Equal("Germany", loaded.Contact[ContactField.WorkCountry]);
    }

    [Fact]
    public void TheNewerSettingsAreShared()
    {
        var settings = new QrSettings { RaiseErrorCorrection = false, TransparentBackground = true, PrintWidth = 75 };

        var loaded = new QrSettings();
        ShareLink.TryLoad(Base + "#" + ShareLink.CreateHash(new QrContent { Type = ContentType.Text, Text = "a" }, settings), new QrContent(), loaded);

        Assert.False(loaded.RaiseErrorCorrection);
        Assert.True(loaded.TransparentBackground);
        Assert.Equal(75, loaded.PrintWidth);
    }

    [Fact]
    public void AnOldLinkWithoutTheNewerSettingsKeepsTheirDefaults()
    {
        var settings = new QrSettings { RaiseErrorCorrection = false, PrintWidth = 75 };

        ShareLink.TryLoad(Base + "#text?text=a&ecc=H&zone=2&color=123456&background=ffffff&png=512", new QrContent(), settings);

        var defaults = new QrSettings();
        Assert.Equal(defaults.RaiseErrorCorrection, settings.RaiseErrorCorrection);
        Assert.Equal(defaults.PrintWidth, settings.PrintWidth);
        Assert.Equal(ErrorCorrection.H, settings.ErrorCorrection);
    }

    [Theory]
    [InlineData(ContentType.Link)]
    [InlineData(ContentType.Email)]
    [InlineData(ContentType.Phone)]
    [InlineData(ContentType.Sms)]
    [InlineData(ContentType.Location)]
    public void TheNewerKindsOfContentGiveTheSameCode(ContentType type)
    {
        var original = new QrContent { Type = type };
        original.Link.Address = "example.com/a page?x=1&y=2";
        original.Email.Address = "info@example.com";
        original.Email.Subject = "Q&A";
        original.Email.Body = "Hello\nthere";
        original.Phone.Number = "+49 30 123456";
        original.Sms.Number = "0170 1234567";
        original.Sms.Message = "At 10:30?";
        original.Location.Latitude = "52,5163";
        original.Location.Longitude = "13.3777";

        var loaded = new QrContent();
        ShareLink.TryLoad(Base + "#" + ShareLink.CreateHash(original, new QrSettings()), loaded, new QrSettings());

        Assert.Equal(type, loaded.Type);
        Assert.Equal(original.ToPayload(), loaded.ToPayload());
    }

    [Fact]
    public void InvalidValuesKeepTheDefaults()
    {
        var settings = new QrSettings();

        ShareLink.TryLoad(Base + "#text?text=a&ecc=2&zone=99&color=red&png=1000", new QrContent(), settings);

        var defaults = new QrSettings();
        Assert.Equal(defaults.ErrorCorrection, settings.ErrorCorrection);
        Assert.Equal(defaults.QuietZone, settings.QuietZone);
        Assert.Equal(defaults.Foreground, settings.Foreground);
        Assert.Equal(defaults.PngWidth, settings.PngWidth);
    }

    [Theory]
    [InlineData(Base)]
    [InlineData(Base + "#")]
    [InlineData(Base + "#text")]
    [InlineData(Base + "#video?text=a")]
    public void AnAddressWithoutInputsChangesNothing(string address)
    {
        var content = new QrContent { Type = ContentType.Text, Text = "kept" };

        Assert.False(ShareLink.TryLoad(address, content, new QrSettings()));
        Assert.Equal("kept", content.Text);
        Assert.Equal(ContentType.Text, content.Type);
    }
}
