using System.Text.Json;
using Search.Core;
using Xunit;

namespace Search.Core.Tests;

[Collection("NoParallel")]
public class LittleTests
{
    [Fact]
    public void LittleWindowsAndTheTrayAreOnForSomeoneWhoHadTheOldSwitchOff()
    {
        // prefs.json from before: "littleLinks" was off by default and written out as false.
        var d = JsonSerializer.Deserialize<PrefsData>("{\"littleLinks\":false,\"peek\":true}", Store.Json)!;
        Assert.True(d.LittleWindows);
        Assert.True(d.StayInTray);
        Assert.Equal(6, d.LittleCloseHours);
    }

    [Fact]
    public void TheLittleWindowKeyIsCtrlAltLAndBelongsToNothingElse()
    {
        var key = Commands.Find("app.little")!.Default!;
        Assert.Equal("Ctrl+Alt+L", key.ToString());
        Assert.Single(Commands.All, c => c.Default == key);
    }
}
