using System.Text;
using System.Text.Json;

namespace WaitingSimulator.Game;

/// <summary>
/// The player's best score at each level and campaign day on each difficulty, kept in a small versioned JSON file in the
/// user's folder, since leaderboards split by difficulty. Loading is tolerant: a missing, damaged or newer file starts
/// with no bests, and a newer one is never saved over.
/// </summary>
internal sealed class Bests(IEnumerable<Best> all)
{
    /// <summary>The newest bests format this game reads and writes.</summary>
    public const int FormatVersion = 1;

    private readonly IReadOnlyList<Best> all = [.. all];

    public static Bests None { get; } = new([]);

    /// <summary>Every best, in the order they were first set.</summary>
    public IReadOnlyList<Best> All => all;

    /// <summary>The best at <paramref name="played"/> on <paramref name="difficulty"/>, if the player has finished it.</summary>
    public Best? Of(string played, Difficulty difficulty) => all.FirstOrDefault(best => best.Played == played && best.Difficulty == difficulty);

    /// <summary>These bests with <paramref name="points"/> at <paramref name="played"/> on <paramref name="difficulty"/> kept if it beats the best there, and whether it did.</summary>
    public (Bests Bests, bool Beaten) With(string played, Difficulty difficulty, int points, string stamp)
    {
        var best = new Best(played, difficulty, points, stamp);
        return Of(played, difficulty) switch
        {
            null => (new([.. all, best]), true),
            { } old when points > old.Points => (new(all.Select(kept => kept == old ? best : kept)), true),
            _ => (this, false),
        };
    }

    /// <summary>The bests in the file at <paramref name="path"/>, or none and why, when it cannot be read; no file is none and no problem.</summary>
    public static (Bests Bests, string? Problem) Load(string path)
    {
        if (!File.Exists(path))
        {
            return (None, null);
        }

        try
        {
            var (bests, problem) = Parse(File.ReadAllText(path));
            return (bests ?? None, problem is null ? null : $"{path}: {problem}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (None, $"{path}: {exception.Message}");
        }
    }

    /// <summary>Writes <paramref name="bests"/> to <paramref name="path"/>; the problems say why it was not, such as a file from a newer game being there.</summary>
    public static IReadOnlyList<string> Save(string path, Bests bests)
    {
        ArgumentNullException.ThrowIfNull(bests);
        try
        {
            if (File.Exists(path) && Version(File.ReadAllText(path)) > FormatVersion)
            {
                return [$"{path}: kept as it is; it is from a newer game"];
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, bests.ToJson());
            return [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [$"{path}: {exception.Message}"];
        }
    }

    private string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", FormatVersion);
            writer.WriteStartArray("bests");
            foreach (var best in all)
            {
                writer.WriteStartObject();
                writer.WriteString("played", best.Played);
                writer.WriteString("difficulty", Difficulties.Name(best.Difficulty));
                writer.WriteNumber("points", best.Points);
                writer.WriteString("stamp", best.Stamp);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static (Bests? Bests, string? Problem) Parse(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (null, "not a JSON object");
            }

            if (!root.TryGetProperty("version", out var version) || !version.TryGetInt32(out var number) || number < 1)
            {
                return (null, "version: missing, or not a bests format version");
            }

            if (number > FormatVersion)
            {
                return (null, $"version: {number} is from a newer game; this one reads up to {FormatVersion}");
            }

            if (!root.TryGetProperty("bests", out var list) || list.ValueKind != JsonValueKind.Array)
            {
                return (null, "bests: missing, or not an array");
            }

            var bests = new List<Best>();
            var index = 0;
            foreach (var item in list.EnumerateArray())
            {
                if (Read(item) is not { } best)
                {
                    return (null, $"bests[{index}]: takes played, difficulty (easy, normal or hard), points from 0 and stamp");
                }

                bests.Add(best);
                index++;
            }

            return (new Bests(bests), null);
        }
        catch (JsonException exception)
        {
            return (null, $"not valid JSON: {exception.Message}");
        }
    }

    private static Best? Read(JsonElement item) =>
        item.ValueKind == JsonValueKind.Object
        && item.TryGetProperty("played", out var played) && played.ValueKind == JsonValueKind.String && played.GetString() is { Length: > 0 } name
        && item.TryGetProperty("difficulty", out var named) && named.ValueKind == JsonValueKind.String
        && Enum.TryParse<Difficulty>(named.GetString(), ignoreCase: true, out var difficulty) && Enum.IsDefined(difficulty)
        && item.TryGetProperty("points", out var points) && points.ValueKind == JsonValueKind.Number && points.TryGetInt32(out var score) && score >= 0
        && item.TryGetProperty("stamp", out var stamp) && stamp.ValueKind == JsonValueKind.String && stamp.GetString() is { Length: > 0 } word
            ? new Best(name, difficulty, score, word)
            : null;

    /// <summary>The version a bests file's text says it is, or 0 when it says none.</summary>
    private static int Version(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("version", out var version)
                && version.TryGetInt32(out var number) ? number : 0;
        }
        catch (JsonException)
        {
            return 0;
        }
    }
}
