namespace QrGenerator.Core.Tests;

public class WifiNetworkTests
{
    [Fact]
    public void AWpaNetworkHasTypeNameAndPassword()
    {
        var wifi = new WifiNetwork { Name = "Home", Password = "secret", Security = WifiSecurity.Wpa };

        Assert.Equal("WIFI:T:WPA;S:Home;P:secret;;", wifi.ToPayload());
    }

    [Fact]
    public void SeparatorsInNameAndPasswordAreEscaped()
    {
        var wifi = new WifiNetwork { Name = "My;Net:1", Password = @"a\b,""c""" };

        Assert.Equal(@"WIFI:T:WPA;S:My\;Net\:1;P:a\\b\,\""c\"";;", wifi.ToPayload());
    }

    [Fact]
    public void AnOpenNetworkHasNoPassword()
    {
        var wifi = new WifiNetwork { Name = "Cafe", Password = "left over", Security = WifiSecurity.None };

        Assert.Equal("WIFI:T:nopass;S:Cafe;;", wifi.ToPayload());
        Assert.False(wifi.HasPassword);
    }

    [Fact]
    public void AHiddenWepNetworkIsMarked()
    {
        var wifi = new WifiNetwork { Name = "Lab", Password = "12345", Security = WifiSecurity.Wep, IsHidden = true };

        Assert.Equal("WIFI:T:WEP;S:Lab;P:12345;H:true;;", wifi.ToPayload());
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("Home", false)]
    public void ANetworkWithoutNameIsEmpty(string name, bool isEmpty)
    {
        Assert.Equal(isEmpty, new WifiNetwork { Name = name }.IsEmpty);
    }
}
