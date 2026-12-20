using Microsoft.Data.Sqlite;

namespace Search.Core;

/// <summary>One cookie as both engines know it. Expires is null for a session cookie.</summary>
public sealed record EngineCookie(string Name, string Value, string Domain, string Path, DateTimeOffset? Expires, bool HttpOnly, bool Secure, int SameSite)
{
    /// <summary>SameSite as WebKit keeps it: 0 None, 1 Lax, 2 Strict.</summary>
    public const int SameSiteNone = 0, SameSiteLax = 1, SameSiteStrict = 2;

    /// <summary>Belongs to the site (registrable domain), whether set for the host only or for the domain (".example.com").</summary>
    public bool OnSite(string site)
    {
        var d = Domain.TrimStart('.').ToLowerInvariant();
        return d == site || d.EndsWith("." + site, StringComparison.Ordinal);
    }
}

/// <summary>
/// WebKit on Windows (the curl port) keeps its cookies in one SQLite file (CookieJarDB, table Cookie) and asks it on every
/// request, so writing rows there is how a tab switched from Chromium stays signed in, and reading them is how one switched
/// back does. The schema is WebKit's: Source/WebCore/platform/network/curl/CookieJarDB.cpp, schema version 2.
/// </summary>
public static class WebKitCookies
{
    const string Create =
        "CREATE TABLE IF NOT EXISTS Cookie (name TEXT NOT NULL, value TEXT, domain TEXT NOT NULL, path TEXT NOT NULL, expires INTEGER NOT NULL, " +
        "size INTEGER NOT NULL, session INTEGER NOT NULL, httponly INTEGER NOT NULL DEFAULT 0, secure INTEGER NOT NULL DEFAULT 0, " +
        "sameSite INTEGER NOT NULL DEFAULT 0, lastupdated INTEGER NOT NULL DEFAULT CURRENT_TIMESTAMP, UNIQUE(name, domain, path));" +
        "CREATE INDEX IF NOT EXISTS domain_index ON Cookie(domain);" +
        "CREATE INDEX IF NOT EXISTS path_index ON Cookie(path);";

    static SqliteConnection Open(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false, DefaultTimeout = 5 }.ToString());
        c.Open();
        using var cmd = c.CreateCommand();
        // A new file gets WebKit's own schema and version, so WebKit takes it as its own rather than starting over.
        cmd.CommandText = "PRAGMA busy_timeout=3000;";
        cmd.ExecuteNonQuery();
        cmd.CommandText = "PRAGMA user_version;";
        var version = Convert.ToInt32(cmd.ExecuteScalar());
        cmd.CommandText = Create + (version == 0 ? "PRAGMA user_version=2;" : "");
        cmd.ExecuteNonQuery();
        return c;
    }

    /// <summary>Copies cookies into WebKit's file; one with the same name, domain and path is replaced.</summary>
    public static int Write(string file, IEnumerable<EngineCookie> cookies)
    {
        using var c = Open(file);
        using var tx = c.BeginTransaction();
        var n = 0;
        foreach (var k in cookies)
        {
            if (k.Expires is { } ex && ex <= DateTimeOffset.UtcNow) continue;
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT OR REPLACE INTO Cookie (name, value, domain, path, expires, size, session, httponly, secure, sameSite) VALUES ($n,$v,$d,$p,$e,$s,$ss,$h,$sec,$same)";
            cmd.Parameters.AddWithValue("$n", k.Name);
            cmd.Parameters.AddWithValue("$v", k.Value);
            cmd.Parameters.AddWithValue("$d", k.Domain.ToLowerInvariant());
            cmd.Parameters.AddWithValue("$p", string.IsNullOrEmpty(k.Path) ? "/" : k.Path);
            cmd.Parameters.AddWithValue("$e", k.Expires is { } e ? e.ToUnixTimeMilliseconds() : 0L);
            cmd.Parameters.AddWithValue("$s", k.Value.Length);
            cmd.Parameters.AddWithValue("$ss", k.Expires is null ? 1 : 0);
            cmd.Parameters.AddWithValue("$h", k.HttpOnly ? 1 : 0);
            cmd.Parameters.AddWithValue("$sec", k.Secure ? 1 : 0);
            cmd.Parameters.AddWithValue("$same", Math.Clamp(k.SameSite, 0, 2));
            n += cmd.ExecuteNonQuery() > 0 ? 1 : 0;
        }
        tx.Commit();
        return n;
    }

    /// <summary>The live cookies WebKit has for a site (registrable domain).</summary>
    public static List<EngineCookie> Read(string file, string site)
    {
        var list = new List<EngineCookie>();
        if (!File.Exists(file) || site.Length == 0) return list;
        using var c = Open(file);
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT name, value, domain, path, expires, httponly, secure, session, sameSite FROM Cookie WHERE (domain = $site OR domain GLOB $glob) AND NOT (session = 0 AND expires < $now)";
        cmd.Parameters.AddWithValue("$site", site);
        cmd.Parameters.AddWithValue("$glob", "*." + site);
        cmd.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var session = r.GetInt32(7) == 1;
            list.Add(new EngineCookie(r.GetString(0), r.IsDBNull(1) ? "" : r.GetString(1), r.GetString(2), r.GetString(3),
                session ? null : DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(4)), r.GetInt32(5) == 1, r.GetInt32(6) == 1, r.GetInt32(8)));
        }
        return list;
    }
}
