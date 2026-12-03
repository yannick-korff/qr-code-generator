namespace QrGenerator.Core.Tests;

public class ContactCardTests
{
    [Fact]
    public void AllFieldsAreWrittenAsVCard()
    {
        var contact = new ContactCard
        {
            FirstName = "Erika",
            LastName = "Mustermann",
            Organization = "Example GmbH",
            JobTitle = "Engineer",
            Phone = "+49 30 123456",
            Email = "erika@example.com",
            Website = "https://example.com",
            Street = "Hauptstraße 1",
            PostalCode = "10115",
            City = "Berlin",
            Country = "Germany",
        };

        string expected = string.Join("\r\n",
            "BEGIN:VCARD",
            "VERSION:3.0",
            "N:Mustermann;Erika;;;",
            "FN:Erika Mustermann",
            "ORG:Example GmbH",
            "TITLE:Engineer",
            "TEL:+49 30 123456",
            "EMAIL:erika@example.com",
            "URL:https://example.com",
            "ADR:;;Hauptstraße 1;Berlin;;10115;Germany",
            "END:VCARD");

        Assert.Equal(expected, contact.ToPayload());
    }

    [Fact]
    public void EmptyFieldsAreLeftOut()
    {
        var contact = new ContactCard { FirstName = "Max", Phone = "0123" };

        string expected = string.Join("\r\n",
            "BEGIN:VCARD", "VERSION:3.0", "N:;Max;;;", "FN:Max", "TEL:0123", "END:VCARD");

        Assert.Equal(expected, contact.ToPayload());
    }

    [Fact]
    public void CommasSemicolonsAndLineBreaksAreEscaped()
    {
        var contact = new ContactCard { LastName = "Smith, Jr.", Organization = "A;B\r\nC" };

        Assert.Contains(@"N:Smith\, Jr.;;;;", contact.ToPayload());
        Assert.Contains(@"ORG:A\;B\nC", contact.ToPayload());
    }

    [Fact]
    public void WithoutNameTheOrganizationIsShown()
    {
        var contact = new ContactCard { Organization = "Example GmbH" };

        Assert.Equal("Example GmbH", contact.DisplayName);
        Assert.Contains("FN:Example GmbH", contact.ToPayload());
    }

    [Fact]
    public void AContactWithOnlySpacesIsEmpty()
    {
        Assert.True(new ContactCard { City = "  " }.IsEmpty);
        Assert.False(new ContactCard { City = "Berlin" }.IsEmpty);
    }
}
