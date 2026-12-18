using Xunit;

namespace Search.Core.Tests;

public class BookmarkAllTests
{
    // Bookmark All Tabs: www.example.com and example.com are one page to Find, but both tabs go in the new folder.
    [Fact]
    public void EveryTabGetsItsPlaceInTheFolder()
    {
        var was = Store.Root; Store.Root = Path.Combine(Path.GetTempPath(), "marks-" + Guid.NewGuid().ToString("N")[..6]);
        try
        {
            var marks = Bookmarks.Load();
            marks.Add("https://example.com/", "Already kept");
            var folder = marks.AddFolder("Personal tabs");
            var added = marks.AddAll(new[] { "example.org", "example.com", "example.net", "www.example.com" }.Select(h => ("https://" + h + "/", "Example Domain")), folder.Id);
            Assert.Equal(4, added);
            Assert.Equal(4, marks.Items.Count(b => b.Folder == folder.Id));
            Assert.Equal(1, marks.Items.Count(b => b.Folder is null));
            Assert.Equal(4, Bookmarks.Load().Items.Count(b => b.Folder == folder.Id));
        }
        finally { Store.Root = was; }
    }
}
