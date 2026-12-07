namespace QrGenerator.Core.Tests;

public class ContactCardTests
{
    [Fact]
    public void TheBasicFieldsAreWrittenAsVCard()
    {
        var contact = new ContactCard
        {
            [ContactField.FirstName] = "Erika",
            [ContactField.LastName] = "Mustermann",
            [ContactField.Mobile] = "+49 170 123456",
            [ContactField.Organization] = "Example GmbH",
            [ContactField.JobTitle] = "Engineer",
            [ContactField.WorkEmail] = "erika@example.com",
            [ContactField.WorkStreet] = "Hauptstraße 1",
            [ContactField.WorkPostalCode] = "10115",
            [ContactField.WorkCity] = "Berlin",
            [ContactField.WorkCountry] = "Germany",
            [ContactField.Website] = "https://example.com",
        };

        string expected = string.Join("\r\n",
            "BEGIN:VCARD",
            "VERSION:3.0",
            "FN:Erika Mustermann",
            "N:Mustermann;Erika",
            "TEL;TYPE=CELL:+49 170 123456",
            "ORG:Example GmbH",
            "TITLE:Engineer",
            "EMAIL;TYPE=INTERNET,WORK:erika@example.com",
            "ADR;TYPE=WORK:;;Hauptstraße 1;Berlin;;10115;Germany",
            "URL:https://example.com",
            "END:VCARD");

        Assert.Equal(expected, contact.ToPayload());
    }

    [Fact]
    public void FieldsOfOneLineGoToTheirParts()
    {
        var contact = new ContactCard
        {
            [ContactField.Prefix] = "Dr.",
            [ContactField.FirstName] = "Erika",
            [ContactField.MiddleName] = "Maria",
            [ContactField.LastName] = "Mustermann",
            [ContactField.Suffix] = "MBA",
            [ContactField.Department] = "Sales",
            [ContactField.HomeCity] = "Köln",
            [ContactField.HomeRegion] = "NRW",
        };

        string payload = contact.ToPayload();

        Assert.Contains("\r\nN:Mustermann;Erika;Maria;Dr.;MBA\r\n", payload);
        Assert.Contains("\r\nFN:Dr. Erika Maria Mustermann MBA\r\n", payload);
        Assert.Contains("\r\nORG:;Sales\r\n", payload);
        Assert.Contains("\r\nADR;TYPE=HOME:;;;Köln;NRW\r\n", payload);
    }

    [Fact]
    public void EveryFieldReachesTheVCard()
    {
        var contact = new ContactCard();

        foreach (ContactField field in ContactField.All)
        {
            contact[field] = "value of " + field.Id;
        }

        string payload = contact.ToPayload();

        Assert.All(ContactField.All, field => Assert.Contains("value of " + field.Id, payload));
    }

    [Fact]
    public void EveryFieldHasItsOwnPlace()
    {
        Assert.Equal(31, ContactField.All.Count);
        Assert.Equal(ContactField.All.Count, ContactField.All.Select(field => field.Id).Distinct().Count());
        Assert.Equal(ContactField.All.Count, ContactField.All.Select(field => (field.Property, field.Part)).Distinct().Count());
        Assert.Equal(11, ContactField.All.Count(field => field.IsBasic));
    }

    [Fact]
    public void EmptyFieldsAreLeftOut()
    {
        var contact = new ContactCard { [ContactField.FirstName] = "Max", [ContactField.Mobile] = "0123" };

        string expected = string.Join("\r\n",
            "BEGIN:VCARD", "VERSION:3.0", "FN:Max", "N:;Max", "TEL;TYPE=CELL:0123", "END:VCARD");

        Assert.Equal(expected, contact.ToPayload());
    }

    [Fact]
    public void CommasSemicolonsAndLineBreaksAreEscaped()
    {
        var contact = new ContactCard
        {
            [ContactField.LastName] = "Smith, Jr.",
            [ContactField.Organization] = "A;B\r\nC",
            [ContactField.Department] = "ends with;",
        };

        Assert.Contains(@"N:Smith\, Jr.", contact.ToPayload());
        Assert.Contains(@"ORG:A\;B\nC;ends with\;", contact.ToPayload());
    }

    [Fact]
    public void WithoutNameTheOrganizationIsShown()
    {
        var contact = new ContactCard { [ContactField.Organization] = "Example GmbH" };

        Assert.Equal("Example GmbH", contact.DisplayName);
        Assert.Contains("FN:Example GmbH\r\nN:\r\n", contact.ToPayload());
    }

    [Fact]
    public void AContactWithOnlySpacesIsEmpty()
    {
        Assert.True(new ContactCard { [ContactField.WorkCity] = "  " }.IsEmpty);
        Assert.False(new ContactCard { [ContactField.WorkCity] = "Berlin" }.IsEmpty);
        Assert.False(new ContactCard { AdditionalLines = "NOTE:hello" }.IsEmpty);
    }

    [Fact]
    public void AdditionalLinesAreWrittenAsTheyAre()
    {
        var contact = new ContactCard
        {
            [ContactField.FirstName] = "Erika",
            AdditionalLines = "X-SOCIALPROFILE;TYPE=linkedin:https://example.com/erika\r\n\r\n  CATEGORIES:work,friends  ",
        };

        Assert.EndsWith(
            "\r\nX-SOCIALPROFILE;TYPE=linkedin:https://example.com/erika\r\nCATEGORIES:work,friends\r\nEND:VCARD",
            contact.ToPayload());
    }

    [Theory]
    [InlineData("NOTE:hello", true)]
    [InlineData("X-ABC;TYPE=x:1", true)]
    [InlineData("no separator", false)]
    [InlineData(":no name", false)]
    [InlineData("END:VCARD", false)]
    [InlineData("begin:vcard", false)]
    [InlineData("VERSION;X=1:4.0", false)]
    public void AnAdditionalLineNeedsANameAndAValue(string line, bool isValid)
    {
        Assert.Equal(isValid, new ContactCard { AdditionalLines = line }.IsValid);
    }

    [Fact]
    public void TheFieldsBehindMoreFieldsAreCounted()
    {
        var contact = new ContactCard
        {
            [ContactField.FirstName] = "Erika",
            [ContactField.Nickname] = "Eri",
            [ContactField.HomeCity] = "Köln",
            AdditionalLines = "NOTE:hello",
        };

        Assert.Equal(3, contact.FilledMoreFieldCount);
    }

    [Fact]
    public void AFullContactIsReadByAScanner()
    {
        var contact = new ContactCard();

        foreach (ContactField field in ContactField.All)
        {
            contact[field] = field.Label + " äö";
        }

        string payload = contact.ToPayload();
        QrSymbol symbol = QrSymbol.TryEncode(payload, ErrorCorrection.H)!;

        Assert.Equal(payload, QrReader.Read(symbol));
    }
}
