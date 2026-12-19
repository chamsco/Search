using Search.Core;
using Xunit;

namespace Search.Core.Tests;

[Collection("NoParallel")]
public class TroveTests
{
    static Trove Fresh()
    {
        Store.Root = Path.Combine(Path.GetTempPath(), "search-trove-" + Guid.NewGuid().ToString("N")[..8]);
        return Trove.Load();
    }

    [Fact]
    public void NewestFirstAndTheHoverStackShowsFour()
    {
        var t = Fresh();
        for (var i = 0; i < 6; i++) t.Add(new TroveItem { Kind = TroveKind.Link, Url = $"https://example.com/{i}", Title = $"Page {i}" });
        Assert.Equal(["Page 5", "Page 4", "Page 3", "Page 2"], t.Latest().Select(x => x.Title));
        Assert.Equal(6, Trove.Load().Items.Count);
    }

    [Fact]
    public void TheSameLinkIsKeptOnceAndComesBackToTheTop()
    {
        var t = Fresh();
        var first = t.Add(new TroveItem { Kind = TroveKind.Link, Url = "https://example.com/a", Title = "A" });
        t.Add(new TroveItem { Kind = TroveKind.Link, Url = "https://example.com/b", Title = "B" });
        var again = t.Add(new TroveItem { Kind = TroveKind.Link, Url = "https://www.example.com/a", Title = "A again" });
        Assert.Equal(first.Id, again.Id);
        Assert.Equal(2, t.Items.Count);
        Assert.Equal("A", t.Items[0].Title);
    }

    [Theory]
    [InlineData(TroveKind.File, "report.pdf", "", "Documents")]
    [InlineData(TroveKind.File, "setup.msi", "", "Apps")]
    [InlineData(TroveKind.File, "photos.zip", "", "Archives")]
    [InlineData(TroveKind.Link, "useEffect – React", "https://react.dev/reference", "Code")]
    [InlineData(TroveKind.Link, "Lo-fi playlist", "https://open.spotify.com/x", "Music")]
    [InlineData(TroveKind.Link, "Hello", "https://www.example.org/item?id=1", "Example")]
    [InlineData(TroveKind.Screenshot, "Search 2026-12-17", "", "Screenshots")]
    [InlineData(TroveKind.Note, "", "", "Notes")]
    [InlineData(TroveKind.Image, "", "https://cdn.example.com/a.png", "Images")]
    public void RulesSortWithoutLeavingThePc(TroveKind kind, string title, string url, string topic)
    {
        var i = new TroveItem { Kind = kind, Title = title, Url = url, Path = kind == TroveKind.File ? @"C:\Downloads\" + title : "" };
        Assert.Equal(topic, TroveSorter.Rules(i));
    }

    [Fact]
    public void ATopicYouChoseIsNeverMovedBySorting()
    {
        var t = Fresh();
        var i = t.Add(new TroveItem { Kind = TroveKind.Link, Url = "https://github.com/x/y", Title = "repo" });
        Assert.Equal("Code", i.Topic);
        t.Sort(i.Id, "Work", "you");
        t.Sort(i.Id, "Reading", "gemini");
        Assert.Equal("Work", t.Find(i.Id)!.Topic);
        Assert.Contains("Work", TroveSorter.Choices(t.Topics()));
    }

    [Fact]
    public void AnotherProfileKeepsItsOwnFile()
    {
        Assert.Equal("trove.json", Trove.FileFor(Spaces.PersonalId));
        Assert.StartsWith("trove-", Trove.FileFor(Guid.NewGuid()));
    }
}
