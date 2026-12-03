namespace QrGenerator.Core.Tests;

public class LocationTests
{
    [Theory]
    [InlineData("52.5163", "13.3777", "geo:52.5163,13.3777")]
    [InlineData("52,5163", " 13,3777 ", "geo:52.5163,13.3777")]
    [InlineData("-33.8568", "151.2153", "geo:-33.8568,151.2153")]
    [InlineData("0.000001", "1e-7", "geo:0.000001,0.0000001")]
    [InlineData("52.123456789", "13", "geo:52.1234568,13")]
    public void ThePlaceIsAGeoLink(string latitude, string longitude, string expected)
    {
        var location = new Location { Latitude = latitude, Longitude = longitude };

        Assert.True(location.IsValid);
        Assert.Equal(expected, location.ToPayload());
    }

    [Theory]
    [InlineData("91", "0")]
    [InlineData("0", "-181")]
    [InlineData("north", "13")]
    [InlineData("NaN", "13")]
    public void CoordinatesOutsideTheEarthAreInvalid(string latitude, string longitude)
    {
        Assert.False(new Location { Latitude = latitude, Longitude = longitude }.IsValid);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("52.5", "")]
    [InlineData(" ", "13.4")]
    public void ALocationIsEmptyUntilBothCoordinatesAreGiven(string latitude, string longitude)
    {
        Assert.True(new Location { Latitude = latitude, Longitude = longitude }.IsEmpty);
    }

    [Fact]
    public void AnInvalidLocationHasNoPayload()
    {
        var location = new Location { Latitude = "95", Longitude = "0" };

        Assert.Throws<InvalidOperationException>(location.ToPayload);
    }

    [Fact]
    public void OnlyALocationCanBeInvalid()
    {
        var content = new QrContent { Type = ContentType.Location };
        content.Location.Latitude = "100";
        content.Location.Longitude = "0";

        Assert.False(content.IsEmpty);
        Assert.False(content.IsValid);

        content.Type = ContentType.Text;
        Assert.True(content.IsValid);
    }
}
