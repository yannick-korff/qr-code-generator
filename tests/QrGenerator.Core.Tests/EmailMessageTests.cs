namespace QrGenerator.Core.Tests;

public class EmailMessageTests
{
    [Fact]
    public void SubjectAndTextAreEscaped()
    {
        var email = new EmailMessage { Address = " info@example.com ", Subject = "Q&A?", Body = "Line 1\nLine 2" };

        Assert.Equal("mailto:info@example.com?subject=Q%26A%3F&body=Line%201%0ALine%202", email.ToPayload());
    }

    [Fact]
    public void CharactersThatWouldBreakTheLinkAreEscapedInTheAddress()
    {
        var email = new EmailMessage { Address = "a&b?c#d@example.com", Subject = "Hi" };

        Assert.Equal("mailto:a%26b%3Fc%23d@example.com?subject=Hi", email.ToPayload());
    }

    [Fact]
    public void EmptyFieldsAreLeftOut()
    {
        Assert.Equal("mailto:info@example.com", new EmailMessage { Address = "info@example.com" }.ToPayload());
        Assert.Equal("mailto:info@example.com?body=Hi", new EmailMessage { Address = "info@example.com", Body = "Hi" }.ToPayload());
    }

    [Fact]
    public void AnEmailWithoutAddressIsEmpty()
    {
        Assert.True(new EmailMessage { Subject = "Hello" }.IsEmpty);
    }
}
