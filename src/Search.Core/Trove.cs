namespace Search.Core;

public enum TroveKind { Link, Image, Note, File, Screenshot }

/// <summary>One thing kept in the Trove: a page, an image, a bit of text, a downloaded file or a screenshot.</summary>
public sealed class TroveItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TroveKind Kind { get; set; }
    public string Title { get; set; } = "";
    /// <summary>The page (a link), where an image or a file came from, or the page a note was taken on.</summary>
    public string Url { get; set; } = "";
    /// <summary>A note's words, or a page's own description.</summary>
    public string Text { get; set; } = "";
    /// <summary>A file on this PC: the download, the screenshot, or the copy of a saved image.</summary>
    public string Path { get; set; } = "";
    public string Topic { get; set; } = "";
    /// <summary>The person chose the topic: sorting never moves it again.</summary>
    public bool UserTopic { get; set; }
    /// <summary>Who chose the topic: "rules", "gemini" or "you".</summary>
    public string SortedBy { get; set; } = "";
    public DateTime Added { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// The Trove (Rainbow's name for it): what you mean to come back to, newest first, each under a topic.
/// Pages and pictures come in from the right-click menu, files from downloads, pictures of pages from screenshots.
/// </summary>
public sealed class Trove
{
    public const int Cap = 2000;
    string fileName = "trove.json";
    List<TroveItem> items = [];
    public event Action? Changed;

    public IReadOnlyList<TroveItem> Items => items;

    public static string FileFor(Guid profile) => profile == Spaces.PersonalId ? "trove.json" : $"trove-{profile:N}.json";

    public static Trove Load(string fileName = "trove.json") =>
        new() { fileName = fileName, items = (Store.Read<List<TroveItem>>(fileName) ?? []).OrderByDescending(i => i.Added).ToList() };

    void Save() { Store.Write(fileName, items); Changed?.Invoke(); }

    /// <summary>The newest few, for the hover stack by the Trove's door.</summary>
    public IReadOnlyList<TroveItem> Latest(int n = 4) => items.Take(n).ToList();

    public TroveItem? Find(Guid id) => items.FirstOrDefault(i => i.Id == id);

    /// <summary>Keep something. A link or an image already kept is brought back to the top instead of kept twice.</summary>
    public TroveItem Add(TroveItem item)
    {
        var same = item.Kind switch
        {
            TroveKind.Link when item.Url.Length > 0 => items.FirstOrDefault(i => i.Kind == TroveKind.Link && History.Identity(i.Url) == History.Identity(item.Url)),
            TroveKind.Image when item.Url.Length > 0 => items.FirstOrDefault(i => i.Kind == TroveKind.Image && i.Url == item.Url),
            TroveKind.File or TroveKind.Screenshot when item.Path.Length > 0 => items.FirstOrDefault(i => string.Equals(i.Path, item.Path, StringComparison.OrdinalIgnoreCase)),
            _ => null,
        };
        if (same is not null)
        {
            items.Remove(same);
            same.Added = DateTime.UtcNow;
            if (same.Title.Length == 0) same.Title = item.Title;
            items.Insert(0, same);
            Save();
            return same;
        }
        if (string.IsNullOrWhiteSpace(item.Topic)) { item.Topic = TroveSorter.Rules(item); item.SortedBy = "rules"; }
        items.Insert(0, item);
        if (items.Count > Cap) items.RemoveRange(Cap, items.Count - Cap);
        Save();
        return item;
    }

    /// <summary>A sorter's answer. One the person gave wins over any that comes later.</summary>
    public void Sort(Guid id, string topic, string by)
    {
        if (Find(id) is not { } i || string.IsNullOrWhiteSpace(topic)) return;
        if (i.UserTopic && by != "you") return;
        i.Topic = topic.Trim();
        i.SortedBy = by;
        if (by == "you") i.UserTopic = true;
        Save();
    }

    public void Rename(Guid id, string title) { if (Find(id) is { } i && !string.IsNullOrWhiteSpace(title)) { i.Title = title.Trim(); Save(); } }

    public void Remove(Guid id) { if (items.RemoveAll(i => i.Id == id) > 0) Save(); }

    public IEnumerable<string> Topics() => items.Select(i => i.Topic).Where(t => t.Length > 0).Distinct();
}

/// <summary>
/// Sorting on this PC, nothing sent anywhere: the kind of thing first (a screenshot, a PDF, an installer), then the words
/// of its title, address and text against a list of topics (Rainbow's keyword scorer), then the site's name.
/// </summary>
public static class TroveSorter
{
    public static readonly Dictionary<string, string[]> Topics = new()
    {
        ["Code"] = ["github", "gitlab", "code", "api", "rust", "python", "javascript", "typescript", "react", "component", "frontend", "backend", "database", "css", "html", "server", "debug", "framework", "developer", "function", "compiler", "bug", "repo", "software", "programming", "stackoverflow", "npm", "docs"],
        ["Design"] = ["design", "figma", "typography", "font", "fonts", "color", "colour", "ui", "ux", "layout", "brand", "illustration", "dribbble", "behance", "icon", "icons"],
        ["News"] = ["news", "breaking", "report", "election", "government", "minister", "court", "police", "war", "times", "bbc", "cnn", "reuters"],
        ["Science"] = ["science", "study", "research", "physics", "biology", "nasa", "climate", "chemistry", "paper", "arxiv"],
        ["Shopping"] = ["buy", "price", "shop", "amazon", "cart", "deal", "sale", "order", "store", "ebay", "etsy"],
        ["Video"] = ["youtube", "video", "watch", "film", "movie", "trailer", "stream", "episode", "netflix", "twitch", "vimeo"],
        ["Music"] = ["music", "song", "album", "spotify", "playlist", "artist", "band", "lyrics", "concert", "soundcloud"],
        ["Food"] = ["recipe", "food", "cook", "restaurant", "meal", "kitchen", "bake", "dinner"],
        ["Travel"] = ["travel", "hotel", "flight", "flights", "trip", "airbnb", "tour", "booking", "maps"],
        ["Money"] = ["finance", "bank", "invest", "stock", "crypto", "market", "tax", "budget", "bitcoin", "invoice", "receipt"],
        ["Health"] = ["health", "doctor", "fitness", "sleep", "diet", "medical", "workout"],
        ["Reading"] = ["essay", "book", "article", "blog", "read", "story", "wikipedia", "novel", "medium", "substack"],
    };

    static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "Documents", [".doc"] = "Documents", [".docx"] = "Documents", [".txt"] = "Documents", [".md"] = "Documents", [".rtf"] = "Documents", [".odt"] = "Documents",
        [".xls"] = "Documents", [".xlsx"] = "Documents", [".csv"] = "Documents", [".ppt"] = "Documents", [".pptx"] = "Documents", [".key"] = "Documents",
        [".png"] = "Images", [".jpg"] = "Images", [".jpeg"] = "Images", [".gif"] = "Images", [".webp"] = "Images", [".svg"] = "Images", [".avif"] = "Images", [".heic"] = "Images",
        [".mp4"] = "Video", [".mov"] = "Video", [".mkv"] = "Video", [".webm"] = "Video",
        [".mp3"] = "Music", [".wav"] = "Music", [".flac"] = "Music", [".m4a"] = "Music",
        [".zip"] = "Archives", [".7z"] = "Archives", [".rar"] = "Archives", [".tar"] = "Archives", [".gz"] = "Archives",
        [".exe"] = "Apps", [".msi"] = "Apps", [".msix"] = "Apps", [".appx"] = "Apps",
    };

    /// <summary>The topics a sorter may choose from: the fixed ones, the kinds of file, and any the person has made.</summary>
    public static IReadOnlyList<string> Choices(IEnumerable<string> existing) =>
        Topics.Keys.Concat(["Documents", "Images", "Archives", "Apps", "Screenshots", "Notes"]).Concat(existing).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static string Rules(TroveItem i)
    {
        if (i.Kind == TroveKind.Screenshot) return Score($"{i.Title} {i.Url} {i.Text}") ?? "Screenshots";
        if (i.Kind == TroveKind.File && ByExtension.TryGetValue(System.IO.Path.GetExtension(i.Path.Length > 0 ? i.Path : i.Title), out var byExt)) return byExt;
        if (Score($"{i.Title} {i.Text} {Host(i.Url)}") is { } scored) return scored;
        if (i.Kind == TroveKind.Image) return "Images";
        if (i.Kind == TroveKind.Note) return "Notes";
        return Host(i.Url) is { Length: > 0 } h ? SiteName(h) : "Saved";
    }

    /// <summary>The topic whose words come up most, or none.</summary>
    public static string? Score(string text)
    {
        var words = System.Text.RegularExpressions.Regex.Split(text.ToLowerInvariant(), "[^a-z0-9]+").Where(w => w.Length > 0).ToList();
        string? best = null;
        var top = 0;
        foreach (var (topic, keys) in Topics)
        {
            var n = words.Count(keys.Contains);
            if (n > top) { top = n; best = topic; }
        }
        return best;
    }

    static string Host(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme.StartsWith("http") ? u.Host : "";

    /// <summary>news.ycombinator.com → Ycombinator: the registrable name, capitalised.</summary>
    static string SiteName(string host)
    {
        var name = Registrable.Domain(host).Split('.')[0];
        return name.Length == 0 ? "Saved" : char.ToUpperInvariant(name[0]) + name[1..];
    }
}
