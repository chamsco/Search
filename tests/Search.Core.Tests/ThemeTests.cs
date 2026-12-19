using Search.Core;
using Xunit;

public class ThemeTests
{
    [Fact]
    public void AccentWinsOverThePresetsTint()
    {
        Assert.Equal(((byte)0x12, (byte)0x34, (byte)0x56), Themes.Tint("Dusk", "#123456"));
        Assert.Equal(Themes.Parse(Themes.Find("Dusk").Tint), Themes.Tint("Dusk", ""));
    }

    [Fact]
    public void NeutralPresetsHaveNoTint()
    {
        Assert.Null(Themes.Tint("Ask", ""));
        Assert.Null(Themes.Tint("Mono", null));
        Assert.True(Themes.Find("Mono").Mono);
    }

    [Fact]
    public void AnUnknownPresetFallsBackToAsk() => Assert.Equal("Ask", Themes.Find("Nope").Name);

    [Theory]
    [InlineData("#5B8DEF", 0x5B, 0x8D, 0xEF)]
    [InlineData("5b8def", 0x5B, 0x8D, 0xEF)]
    [InlineData(" #abc ", 0xAA, 0xBB, 0xCC)]
    public void HexIsRead(string hex, int r, int g, int b) => Assert.Equal(((byte)r, (byte)g, (byte)b), Themes.Parse(hex));

    [Theory]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData(null)]
    public void BadHexIsNothing(string? hex) => Assert.Null(Themes.Parse(hex));

    [Fact]
    public void HexRoundTrips() => Assert.Equal("#5B8DEF", Themes.Hex(Themes.Parse("#5b8def")!.Value));

    [Fact]
    public void HsvCorners()
    {
        Assert.Equal(((byte)255, (byte)0, (byte)0), Themes.FromHsv(0, 1, 1));
        Assert.Equal(((byte)0, (byte)255, (byte)0), Themes.FromHsv(120, 1, 1));
        Assert.Equal(((byte)0, (byte)0, (byte)255), Themes.FromHsv(240, 1, 1));
        Assert.Equal(((byte)255, (byte)0, (byte)0), Themes.FromHsv(360, 1, 1));
        Assert.Equal(((byte)128, (byte)128, (byte)128), Themes.FromHsv(77, 0, 0.5));
    }

    [Fact]
    public void MixLeansAGreyTowardTheTint()
    {
        // The dark ground (0.11) with Dusk at 13%: still dark, but blue over green over nothing.
        var (r, g, b) = Themes.Mix(0.11, Themes.Parse("#7C6CD0"), 0.13);
        Assert.True(r < 60 && g < 60 && b < 70);
        Assert.True(b > g + 6 && b > r);
        Assert.Equal(((byte)28, (byte)28, (byte)28), Themes.Mix(0.11, null, 0.13));
    }
}
