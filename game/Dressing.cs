using System.Text.Json;

namespace WaitingSimulator.Game;

/// <summary>
/// How a level looks, from its file's <c>title</c> and <c>dressing</c>, which the sim ignores: the name the menu and the
/// result screen give it, the kind of place it is and the sign on the wall behind the clerk. A level that says nothing
/// is a post office called by its file name; one that says something wrong is too, with the problem said. Posters are
/// notices on the side walls, the line's unwritten rules written down.
/// </summary>
internal sealed record Dressing(string Title, Theme Theme, string Sign, IReadOnlyList<string> Posters)
{
    /// <summary>The most posters a room has room for.</summary>
    public const int MaxPosters = 4;

    /// <summary>The longest poster that fits.</summary>
    public const int MaxPosterLength = 60;

    private const string DefaultSign = "PLEASE WAIT";

    /// <summary>The longest sign that fits on the wall.</summary>
    public const int MaxSignLength = 24;

    /// <summary>How the level file <paramref name="json"/>, saved as <paramref name="name"/>, looks; problems name the field.</summary>
    public static (Dressing Dressing, IReadOnlyList<string> Problems) Parse(string json, string name)
    {
        ArgumentNullException.ThrowIfNull(json);
        var fallback = new Dressing(Titled(name), Theme.PostOffice, DefaultSign, []);
        var problems = new List<string>();
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (fallback, ["the file is not a JSON object"]);
            }

            var title = Text(root, "title", "title", problems) ?? fallback.Title;
            if (!root.TryGetProperty("dressing", out var dressing))
            {
                return (fallback with { Title = title }, problems);
            }

            if (dressing.ValueKind != JsonValueKind.Object)
            {
                return (fallback with { Title = title }, ["dressing: not an object"]);
            }

            var theme = Text(dressing, "theme", "dressing.theme", problems) is { } named ? ThemeNamed(named, problems) : Theme.PostOffice;
            var sign = Text(dressing, "sign", "dressing.sign", problems) ?? DefaultSign;
            if (sign.Length > MaxSignLength)
            {
                problems.Add($"dressing.sign: longer than {MaxSignLength} characters");
                sign = DefaultSign;
            }

            var posters = new List<string>();
            if (dressing.TryGetProperty("posters", out var listed))
            {
                if (listed.ValueKind != JsonValueKind.Array)
                {
                    problems.Add("dressing.posters: not an array");
                }
                else
                {
                    var index = 0;
                    foreach (var poster in listed.EnumerateArray())
                    {
                        if (poster.ValueKind != JsonValueKind.String || poster.GetString() is not { Length: > 0 and <= MaxPosterLength } text)
                        {
                            problems.Add($"dressing.posters[{index}]: not a string of 1 to {MaxPosterLength} characters");
                        }
                        else if (posters.Count == MaxPosters)
                        {
                            problems.Add($"dressing.posters[{index}]: a room holds at most {MaxPosters}");
                        }
                        else
                        {
                            posters.Add(text);
                        }

                        index++;
                    }
                }
            }

            return (new Dressing(title, theme, sign, posters), problems);
        }
        catch (JsonException exception)
        {
            return (fallback, [$"not valid JSON: {exception.Message}"]);
        }
    }

    /// <summary>A file name as a title: "airport-security" is "Airport security".</summary>
    public static string Titled(string name) =>
        name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..].Replace('-', ' ');

    private static Theme ThemeNamed(string named, List<string> problems)
    {
        var found = Enum.GetValues<Theme>().Where(theme => JsonNamingPolicy.CamelCase.ConvertName(theme.ToString()) == named).ToList();
        if (found.Count == 0)
        {
            problems.Add($"dressing.theme: \"{named}\" is not one of {string.Join(", ", Enum.GetValues<Theme>().Select(theme => JsonNamingPolicy.CamelCase.ConvertName(theme.ToString())))}");
            return Theme.PostOffice;
        }

        return found[0];
    }

    /// <summary>The non-empty string field <paramref name="field"/> of <paramref name="parent"/>; null if it is absent, and with a problem if it is not such a string.</summary>
    private static string? Text(JsonElement parent, string field, string path, List<string> problems)
    {
        if (!parent.TryGetProperty(field, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text)
        {
            return text;
        }

        problems.Add($"{path}: not a non-empty string");
        return null;
    }
}
