using System.Text.Json;
using WaitingSim.Runner;

namespace WaitingSim.Tests;

public sealed class DayCommandTests
{
    private static readonly string ShippedData = Path.Combine(AppContext.BaseDirectory, "data");

    [Fact]
    public void An_attentive_bot_runs_every_errand_of_the_shipped_day_before_closing()
    {
        var (code, output, error) = Run("day", "--data", ShippedData, "--json");

        Assert.Equal(ExitCode.Success, code);
        Assert.Empty(error);
        using var report = JsonDocument.Parse(output);
        Assert.Equal("done", report.RootElement.GetProperty("ended").GetString());
        Assert.True(report.RootElement.GetProperty("points").GetInt32() > 0);
    }

    [Fact]
    public void The_post_office_turns_the_bot_away_once_and_serves_it_the_second_time()
    {
        var (_, output, _) = Run("day", "--data", ShippedData, "--json");

        using var report = JsonDocument.Parse(output);
        var stops = report.RootElement.GetProperty("stops").EnumerateArray().ToList();
        Assert.Equal(("post-office", "twisted"), (stops[0].GetProperty("level").GetString(), stops[0].GetProperty("next").GetString()));
        Assert.Equal(JsonValueKind.Null, stops[0].GetProperty("points").ValueKind);
        Assert.Equal(("post-office", "nextErrand"), (stops[1].GetProperty("level").GetString(), stops[1].GetProperty("next").GetString()));
    }

    [Fact]
    public void A_bot_that_is_always_turned_away_finds_everything_closed()
    {
        var (_, output, _) = Run("day", "--data", ShippedData, "--bot", "distracted", "--json");

        using var report = JsonDocument.Parse(output);
        Assert.Equal("closed", report.RootElement.GetProperty("ended").GetString());
        Assert.Equal(0, report.RootElement.GetProperty("points").GetInt32());
    }

    [Theory]
    [InlineData("--bot", "sleepy")]
    [InlineData("--day", "../secrets")]
    [InlineData("--weather")]
    public void A_bad_option_is_refused_with_usage(params string[] args)
    {
        var (code, _, error) = Run(["day", .. args]);

        Assert.Equal(ExitCode.Usage, code);
        Assert.StartsWith("day: ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_day_file_is_a_data_problem_naming_it()
    {
        var (code, _, error) = Run("day", "--data", ShippedData, "--day", "weekend");

        Assert.Equal(ExitCode.DataProblem, code);
        Assert.Contains("weekend.json", error, StringComparison.Ordinal);
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Cli.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }
}
