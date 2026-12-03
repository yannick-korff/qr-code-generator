namespace QrGenerator.Core.Tests;

public class PhoneAndSmsTests
{
    [Theory]
    [InlineData("+49 (30) 123-456", "+4930123456")]
    [InlineData(" 030 / 123 456 ", "030123456")]
    [InlineData("0049 30 1", "0049301")]
    [InlineData("call me", "")]
    public void OnlyDigitsAndALeadingPlusAreKept(string number, string expected)
    {
        Assert.Equal(expected, PhoneNumber.Normalize(number));
    }

    [Fact]
    public void APhoneCallIsATelLink()
    {
        Assert.Equal("tel:+4930123456", new PhoneCall { Number = "+49 30 123456" }.ToPayload());
        Assert.True(new PhoneCall { Number = " - " }.IsEmpty);
    }

    [Fact]
    public void AnSmsKeepsColonsInItsText()
    {
        var sms = new SmsMessage { Number = "+49 170 1234567", Message = "Meeting at 10:30" };

        Assert.Equal("SMSTO:+491701234567:Meeting at 10:30", sms.ToPayload());
    }
}
