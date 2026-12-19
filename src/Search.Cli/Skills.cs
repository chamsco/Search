using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Search.Cli;

/// <summary>
/// The agent skill that ships inside search-cli: printed by `search-cli skill`, written into an agent's skills
/// folder by `search-cli skills install`. A folder counts as ours only when it holds our marker; anything else
/// with the same name is left alone unless --replace.
/// </summary>
static class Skills
{
    const string Folder = "search-cli";
    const string Marker = ".search-cli-skill";

    public static string Text()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("skill/SKILL.md")!;
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    static readonly Dictionary<string, (string User, string Project)> Targets = new()
    {
        ["claude-code"] = (Path.Combine(".claude", "skills"), Path.Combine(".claude", "skills")),
        ["codex"] = (Path.Combine(".agents", "skills"), Path.Combine(".agents", "skills")),
        ["general"] = (Path.Combine(".agents", "skills"), Path.Combine(".agents", "skills")),
        ["cursor"] = (Path.Combine(".cursor", "skills"), Path.Combine(".cursor", "skills")),
        ["opencode"] = (Path.Combine(".config", "opencode", "skills"), Path.Combine(".opencode", "skills")),
    };

    public static int Run(List<string> args)
    {
        var sub = args.FirstOrDefault() ?? "";
        if (sub == "list") { Console.Out.WriteLine("search-cli\tDrive the running Search browser from the terminal: snapshot refs, click, fill, read, screenshot"); return 0; }
        if (sub != "install") { Console.Error.WriteLine("✗ skills install --target claude-code|codex|cursor|opencode|general [--project] [--replace], or skills get, or skills list (usage_error)"); return 2; }
        var targets = new List<string>();
        for (var i = 1; i < args.Count; i++) if (args[i] == "--target" && i + 1 < args.Count) targets.Add(args[++i]);
        var project = args.Contains("--project");
        var replace = args.Contains("--replace");
        if (targets.Count == 0) targets.Add("claude-code");
        var text = Text();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16].ToLowerInvariant();
        var failed = false;
        foreach (var t in targets.Distinct())
        {
            if (!Targets.TryGetValue(t, out var where)) { Console.Error.WriteLine($"✗ unknown target {t}: claude-code, codex, cursor, opencode or general (usage_error)"); return 2; }
            var root = project ? Path.Combine(Environment.CurrentDirectory, where.Project) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), where.User);
            var dir = Path.Combine(root, Folder);
            var ours = File.Exists(Path.Combine(dir, Marker));
            if (Directory.Exists(dir) && !ours && !replace)
            {
                Console.Error.WriteLine($"✗ {dir} holds a skill that isn't search-cli's; --replace removes it and installs fresh (refused)");
                failed = true;
                continue;
            }
            if (Directory.Exists(dir) && !ours && replace)
            {
                var info = new DirectoryInfo(dir);
                if (info.LinkTarget is not null) info.Delete(); else info.Delete(true);
            }
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "SKILL.md");
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            File.Move(tmp, path, overwrite: true);
            File.WriteAllText(Path.Combine(dir, Marker), $"vendor=search-cli\nversion={Assembly.GetExecutingAssembly().GetName().Version}\nhash={hash}\n");
            Console.Out.WriteLine($"✓ installed the search-cli skill in {dir}");
        }
        return failed ? 1 : 0;
    }
}
