using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Search.Core;

/// <summary>
/// What search-cli and the running Search say to each other: one JSON line each way over a named pipe
/// that only this Windows account can open (docs/CLI.md). The pipe is named after the data folder,
/// so a test run with SEARCH_DATA has its own.
/// </summary>
public static class ControlWire
{
    /// <summary>Bumped when a request or an answer changes shape; both ends say which they speak.</summary>
    public const int Version = 1;
    /// <summary>The command the program is installed as (one place, so the public rename touches one line).</summary>
    public const string Command = "search-cli";
    /// <summary>A request line, or an answer line, can't be longer than this.</summary>
    public const int MaxLine = 4 * 1024 * 1024;

    /// <summary>The same id the app uses for its single-instance mutex: the data folder, hashed.</summary>
    public static string Id() =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Store.File("x").ToLowerInvariant())))[..16];

    public static string PipeName() => "Search.Control." + Id();

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}

/// <summary>One command from search-cli. Argv is the command as typed after the global flags.</summary>
public sealed class ControlRequest
{
    public int V { get; set; } = ControlWire.Version;
    public List<string> Argv { get; set; } = [];
    public string Session { get; set; } = "default";
    /// <summary>A tab id (t-…) or a 1-based position that this command, and no other, acts on.</summary>
    public string? Tab { get; set; }
    /// <summary>Who ran search-cli, as it could tell from its parent processes (display only).</summary>
    public string? Caller { get; set; }
    /// <summary>Where search-cli ran, so a relative path (a screenshot) lands where the agent expects.</summary>
    public string? Cwd { get; set; }
    /// <summary>What search-cli read from stdin, for batch and eval --stdin.</summary>
    public string? Stdin { get; set; }
    /// <summary>How long the whole command may take, in milliseconds.</summary>
    public int? TimeoutMs { get; set; }
}

/// <summary>The answer: text for a person or an agent reading the terminal, data for --json.</summary>
public sealed class ControlReply
{
    public bool Success { get; set; }
    public string? Text { get; set; }
    public JsonElement? Data { get; set; }
    public string? Error { get; set; }
    public string? Code { get; set; }

    public static ControlReply Ok(string text, object? data = null) => new()
    {
        Success = true, Text = text,
        Data = data is null ? null : JsonSerializer.SerializeToElement(data, ControlWire.Json),
    };

    public static ControlReply Fail(string code, string error) => new() { Success = false, Code = code, Error = error };
}

/// <summary>Errors with a code an agent can act on.</summary>
public sealed class ControlException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
