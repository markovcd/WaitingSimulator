using System.Text.Json;

namespace WaitingSim;

/// <summary>The knobs a designer turns, read from <c>data/tuning.json</c>.</summary>
/// <param name="GraceWindowTicks">How many ticks a gap can stay open before the grace window expires.</param>
/// <param name="Zones">Where each spacing zone ends.</param>
/// <param name="WalkSpeed">Top walking speed, in meters per second.</param>
/// <param name="WalkAcceleration">How quickly walking speeds up, slows down and turns, in meters per second squared.</param>
/// <param name="Patience">How patience drains, recovers and shows.</param>
/// <param name="Ripple">How the line moves on its own; without it, an agent given no command stands still.</param>
/// <param name="Cutter">When a cutter slides into a gap; without it, cutters stand where they are.</param>
/// <param name="StepOut">How the line treats an agent that steps out and back in; without it, stepping out leaves the line at once and stepping in joins it anywhere.</param>
/// <param name="Bodies">How agents keep out of each other; without it, agents walk through each other.</param>
/// <param name="Arrivals">How often newcomers arrive at a level's entrance; without it, nobody arrives.</param>
/// <param name="Distractions">What competes with watching the line; without it, nothing does.</param>
/// <param name="Staring">How glancing back too long drains the person behind; without it, glancing back costs nothing.</param>
/// <param name="LetPast">What waving the person behind past does; without it, or without a step out, waving does nothing.</param>
/// <param name="Crowd">How a crowd at a counter behaves; a crowd level needs it, and a line ignores it.</param>
/// <param name="Score">What a run is worth in arcade; without it, runs are not scored.</param>
public sealed record Tuning(
    int GraceWindowTicks,
    ZoneLimits Zones,
    float WalkSpeed,
    float WalkAcceleration,
    PatienceTuning Patience,
    RippleTuning? Ripple = null,
    StepOutTuning? StepOut = null,
    CutterTuning? Cutter = null,
    BodyTuning? Bodies = null,
    ArrivalTuning? Arrivals = null,
    DistractionTuning? Distractions = null,
    StaringTuning? Staring = null,
    LetPastTuning? LetPast = null,
    CrowdTuning? Crowd = null,
    ScoreTuning? Score = null)
{
    /// <summary>The newest tuning format this sim reads.</summary>
    public const int FormatVersion = 1;

    /// <summary>The longest duration a tuning sets: an hour.</summary>
    public const int MaxDurationTicks = 60 * 60 * TickRate.PerSecond;

    /// <summary>Reads a tuning file's text. Problems name the field they concern.</summary>
    public static Parsed<Tuning> Parse(string json) => JsonFile.Read(json, "tuning", FormatVersion, Read);

    private static Tuning Read(JsonElement root, List<string> problems)
    {
        var graceWindowTicks = JsonFile.Integer(root, "graceWindowTicks", problems);
        if (graceWindowTicks < 0)
        {
            problems.Add("graceWindowTicks: must not be negative");
        }

        var zones = JsonFile.Section(root, "zones", problems);
        var bumpBelow = JsonFile.Positive(zones, "zones.bumpBelowMeters", problems);
        var tightBelow = JsonFile.Positive(zones, "zones.tightBelowMeters", problems);
        var looseBelow = JsonFile.Positive(zones, "zones.looseBelowMeters", problems);
        if (!(bumpBelow < tightBelow && tightBelow < looseBelow) && problems.Count == 0)
        {
            problems.Add("zones: bumpBelowMeters, tightBelowMeters and looseBelowMeters must increase in that order");
        }

        var walking = JsonFile.Section(root, "walking", problems);
        var speed = JsonFile.Positive(walking, "walking.speedMetersPerSecond", problems);
        var acceleration = JsonFile.Positive(walking, "walking.accelerationMetersPerSecondSquared", problems);

        var limits = new ZoneLimits(bumpBelow, tightBelow, looseBelow);
        return new(
            graceWindowTicks,
            limits,
            speed,
            acceleration,
            ReadPatience(root, problems),
            ReadRipple(root, limits, problems),
            ReadStepOut(root, problems),
            ReadCutter(root, problems),
            ReadBodies(root, limits, problems),
            ReadArrivals(root, problems),
            ReadDistractions(root, problems),
            ReadStaring(root, problems),
            ReadLetPast(root, problems),
            ReadCrowd(root, problems),
            ReadScore(root, problems));
    }

    /// <summary>Reads the <c>score</c> object, which a tuning file may leave out.</summary>
    private static ScoreTuning? ReadScore(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("score", out _))
        {
            return null;
        }

        var score = JsonFile.Section(root, "score", problems);
        var served = JsonFile.Integer(score, "score.served", problems);
        var points = new Dictionary<ScoreItem, int>();
        if (JsonFile.Section(score, "score.points", problems) is { } section)
        {
            foreach (var item in section.EnumerateObject())
            {
                var path = $"score.points.{item.Name}";
                if (!Enum.TryParse<ScoreItem>(item.Name, ignoreCase: true, out var named) || named == ScoreItem.Served || JsonNamingPolicy.CamelCase.ConvertName(named.ToString()) != item.Name)
                {
                    problems.Add($"{path}: not something the score counts ({string.Join(", ", Enum.GetValues<ScoreItem>().Where(known => known != ScoreItem.Served).Select(known => JsonNamingPolicy.CamelCase.ConvertName(known.ToString())))})");
                    continue;
                }

                points[named] = JsonFile.Integer(section, path, problems);
            }
        }

        var stamps = new List<Stamp>();
        var items = JsonFile.Items(score, "score.stamps", problems);
        for (var i = 0; i < items.Count; i++)
        {
            var stamp = new Stamp(JsonFile.Integer(items[i], JsonFile.Invariant($"score.stamps[{i}].from"), problems), JsonFile.Text(items[i], JsonFile.Invariant($"score.stamps[{i}].word"), problems));
            if (stamps.Count > 0 && stamp.From >= stamps[^1].From && problems.Count == 0)
            {
                problems.Add(JsonFile.Invariant($"score.stamps[{i}].from: stamps go from the highest score down"));
            }

            stamps.Add(stamp);
        }

        return new(served, points, stamps, JsonFile.Text(score, "score.void", problems));
    }

    /// <summary>Reads the <c>crowd</c> object, which a tuning file may leave out.</summary>
    private static CrowdTuning? ReadCrowd(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("crowd", out _))
        {
            return null;
        }

        var crowd = JsonFile.Section(root, "crowd", problems);
        var pick = Duration(crowd, "crowd.pickTicks", problems);
        var memory = Duration(crowd, "crowd.clerkMemoryTicks", problems);
        var letThrough = Duration(crowd, "crowd.letThroughAfterTicks", problems);
        var pass = Duration(crowd, "crowd.passTicks", problems);
        var service = ReadTicks(crowd, "crowd.serviceTicks", problems);
        var arrival = ReadTicks(crowd, "crowd.arrivalTicks", problems);
        if ((service.Min < 1 || arrival.Min < 1) && problems.Count == 0)
        {
            problems.Add("crowd: serviceTicks.min and arrivalTicks.min must be at least 1");
        }

        var glanceReach = JsonFile.Positive(crowd, "crowd.glanceReachMeters", problems);
        var waveReach = JsonFile.Positive(crowd, "crowd.waveReachMeters", problems);
        if (waveReach < glanceReach && problems.Count == 0)
        {
            problems.Add("crowd.waveReachMeters: must be at least glanceReachMeters, or waving would hide you");
        }

        var share = crowd is { } section && section.TryGetProperty("cutterShare", out _) ? JsonFile.Positive(crowd, "crowd.cutterShare", problems) : 0f;
        if (share > 1f && problems.Count == 0)
        {
            problems.Add("crowd.cutterShare: must be from 0 up to 1");
        }

        var sway = ReadTicks(crowd, "crowd.swayTicks", problems);
        if (sway.Min < 1 && problems.Count == 0)
        {
            problems.Add("crowd.swayTicks: min must be at least 1");
        }

        var press = Share(crowd, "crowd.pressShare", problems);
        var swayShare = Share(crowd, "crowd.swayShare", problems);
        var give = Share(crowd, "crowd.give", problems);

        return new(
            JsonFile.Positive(crowd, "crowd.glanceMetersPerSecond", problems),
            glanceReach,
            waveReach,
            JsonFile.Positive(crowd, "crowd.waveDrainPerSecond", problems),
            JsonFile.Positive(crowd, "crowd.frontMeters", problems),
            pick,
            service,
            memory,
            JsonFile.Positive(crowd, "crowd.sightMeters", problems),
            JsonFile.Positive(crowd, "crowd.servedAheadHit", problems),
            JsonFile.Positive(crowd, "crowd.falseClaimHit", problems),
            JsonFile.Positive(crowd, "crowd.squeezeDrainPerSecond", problems),
            letThrough,
            pass,
            JsonFile.Positive(crowd, "crowd.standOffMeters", problems),
            press,
            swayShare,
            sway,
            JsonFile.Positive(crowd, "crowd.shoveMetersPerSecond", problems),
            give,
            JsonFile.Positive(crowd, "crowd.recoveryPerSecond", problems),
            arrival,
            share);
    }

    /// <summary>The share at <paramref name="path"/>, above 0 and at most 1.</summary>
    private static float Share(JsonElement? parent, string path, List<string> problems)
    {
        var share = JsonFile.Positive(parent, path, problems);
        if (share > 1f && problems.Count == 0)
        {
            problems.Add($"{path}: must be above 0 and at most 1");
        }

        return share;
    }

    /// <summary>The duration at <paramref name="path"/>, from 1 tick up to <see cref="MaxDurationTicks"/>.</summary>
    private static int Duration(JsonElement? parent, string path, List<string> problems)
    {
        var ticks = JsonFile.Integer(parent, path, problems);
        if (ticks is < 1 or > MaxDurationTicks && problems.Count == 0)
        {
            problems.Add(JsonFile.Invariant($"{path}: must be from 1 up to {MaxDurationTicks}"));
        }

        return ticks;
    }

    /// <summary>Reads the <c>letPast</c> object, which a tuning file may leave out.</summary>
    private static LetPastTuning? ReadLetPast(JsonElement root, List<string> problems) =>
        root.TryGetProperty("letPast", out _)
            ? new(JsonFile.Positive(JsonFile.Section(root, "letPast", problems), "letPast.recovery", problems))
            : null;

    /// <summary>Reads the <c>staring</c> object, which a tuning file may leave out.</summary>
    private static StaringTuning? ReadStaring(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("staring", out _))
        {
            return null;
        }

        var staring = JsonFile.Section(root, "staring", problems);
        var after = JsonFile.Integer(staring, "staring.afterTicks", problems);
        if (after is < 1 or > MaxDurationTicks && problems.Count == 0)
        {
            problems.Add(JsonFile.Invariant($"staring.afterTicks: must be from 1 up to {MaxDurationTicks}"));
        }

        return new(after, JsonFile.Positive(staring, "staring.drainPerSecond", problems));
    }

    /// <summary>Reads the <c>distractions</c> object, which a tuning file may leave out, as it may each distraction in it.</summary>
    private static DistractionTuning? ReadDistractions(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("distractions", out _))
        {
            return null;
        }

        var distractions = JsonFile.Section(root, "distractions", problems);
        DroppedTicketTuning? ticket = null;
        if (distractions is { } section && section.TryGetProperty("droppedTicket", out _))
        {
            var dropped = JsonFile.Section(distractions, "distractions.droppedTicket", problems);
            var interval = ReadTicks(dropped, "distractions.droppedTicket.intervalTicks", problems);
            if (interval.Min < 1 && problems.Count == 0)
            {
                problems.Add("distractions.droppedTicket.intervalTicks: min must be at least 1");
            }

            ticket = new(interval, JsonFile.Positive(dropped, "distractions.droppedTicket.pickupMeters", problems));
        }

        SmallTalkTuning? talk = null;
        if (distractions is { } talkSection && talkSection.TryGetProperty("smallTalk", out _))
        {
            talk = ReadSmallTalk(JsonFile.Section(distractions, "distractions.smallTalk", problems), problems);
        }

        PhoneTuning? phone = null;
        if (distractions is { } phoneSection && phoneSection.TryGetProperty("phone", out _))
        {
            var held = JsonFile.Section(distractions, "distractions.phone", problems);
            var buzz = ReadTicks(held, "distractions.phone.buzzTicks", problems);
            if (buzz.Min < 1 && problems.Count == 0)
            {
                problems.Add("distractions.phone.buzzTicks: min must be at least 1");
            }

            var read = Duration(held, "distractions.phone.readTicks", problems);
            var most = JsonFile.Integer(held, "distractions.phone.maxUnread", problems);
            if (most < 1 && problems.Count == 0)
            {
                problems.Add("distractions.phone.maxUnread: must be at least 1");
            }

            phone = new(buzz, read, most);
        }

        return new(ticket, talk, phone);
    }

    private static SmallTalkTuning ReadSmallTalk(JsonElement? talk, List<string> problems)
    {
        var interval = ReadTicks(talk, "distractions.smallTalk.intervalTicks", problems);
        var length = ReadTicks(talk, "distractions.smallTalk.talkTicks", problems);
        if ((interval.Min < 1 || length.Min < 1) && problems.Count == 0)
        {
            problems.Add("distractions.smallTalk: intervalTicks.min and talkTicks.min must be at least 1");
        }

        var share = JsonFile.Positive(talk, "distractions.smallTalk.listenShare", problems);
        if (share > 1f && problems.Count == 0)
        {
            problems.Add("distractions.smallTalk.listenShare: must be above 0 and at most 1");
        }

        return new(
            interval,
            length,
            share,
            JsonFile.Positive(talk, "distractions.smallTalk.listenedRecovery", problems),
            JsonFile.Positive(talk, "distractions.smallTalk.ignoredHit", problems));
    }

    /// <summary>Reads the <c>arrivals</c> object, which a tuning file may leave out.</summary>
    private static ArrivalTuning? ReadArrivals(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("arrivals", out _))
        {
            return null;
        }

        var arrivals = JsonFile.Section(root, "arrivals", problems);
        var interval = ReadTicks(arrivals, "arrivals.intervalTicks", problems);
        if (interval.Min < 1 && problems.Count == 0)
        {
            problems.Add("arrivals.intervalTicks: min must be at least 1");
        }

        var share = arrivals is { } section && section.TryGetProperty("cutterShare", out _) ? JsonFile.Positive(arrivals, "arrivals.cutterShare", problems) : 0f;
        if (share > 1f && problems.Count == 0)
        {
            problems.Add("arrivals.cutterShare: must be from 0 up to 1");
        }

        var most = arrivals is { } maxSection && maxSection.TryGetProperty("maxCutters", out _) ? JsonFile.Integer(arrivals, "arrivals.maxCutters", problems) : 1;
        if (most < 1 && problems.Count == 0)
        {
            problems.Add("arrivals.maxCutters: must be at least 1");
        }

        return new(interval, share, most);
    }

    /// <summary>Reads the <c>bodies</c> object, which a tuning file may leave out.</summary>
    private static BodyTuning? ReadBodies(JsonElement root, ZoneLimits zones, List<string> problems)
    {
        if (!root.TryGetProperty("bodies", out _))
        {
            return null;
        }

        var bodies = JsonFile.Section(root, "bodies", problems);
        var radius = JsonFile.Positive(bodies, "bodies.radiusMeters", problems);
        if (!(radius * 2f < zones.BumpBelow) && problems.Count == 0)
        {
            problems.Add("bodies.radiusMeters: two radii must be below zones.bumpBelowMeters, or walking into someone is never a bump");
        }

        var rebound = JsonFile.Positive(bodies, "bodies.rebound", problems);
        if (rebound > 1f && problems.Count == 0)
        {
            problems.Add("bodies.rebound: must be at most 1");
        }

        return new(radius, rebound);
    }

    /// <summary>Reads the <c>cutter</c> object, which a tuning file may leave out.</summary>
    private static CutterTuning? ReadCutter(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("cutter", out _))
        {
            return null;
        }

        var cutter = JsonFile.Section(root, "cutter", problems);
        var afterGrace = JsonFile.Integer(cutter, "cutter.afterGraceTicks", problems);
        if (afterGrace is < 0 or > MaxDurationTicks && problems.Count == 0)
        {
            problems.Add(JsonFile.Invariant($"cutter.afterGraceTicks: must be from 0 up to {MaxDurationTicks}"));
        }

        return new(afterGrace, JsonFile.Positive(cutter, "cutter.blameHit", problems));
    }

    /// <summary>Reads the <c>stepOut</c> object, which a tuning file may leave out.</summary>
    private static StepOutTuning? ReadStepOut(JsonElement root, List<string> problems)
    {
        if (!root.TryGetProperty("stepOut", out _))
        {
            return null;
        }

        var stepOut = JsonFile.Section(root, "stepOut", problems);
        var holdTicks = JsonFile.Integer(stepOut, "stepOut.spotHoldTicks", problems);
        if (holdTicks is < 0 or > MaxDurationTicks && problems.Count == 0)
        {
            problems.Add(JsonFile.Invariant($"stepOut.spotHoldTicks: must be from 0 up to {MaxDurationTicks}"));
        }

        var cutIn = JsonFile.Section(stepOut, "stepOut.cutIn", problems);
        var pastGrace = JsonFile.Positive(cutIn, "stepOut.cutIn.pastGraceHit", problems);
        var gap = JsonFile.Positive(cutIn, "stepOut.cutIn.gapHit", problems);
        var loose = JsonFile.Positive(cutIn, "stepOut.cutIn.looseHit", problems);
        var miss = JsonFile.Positive(cutIn, "stepOut.cutIn.missHit", problems);
        var passed = cutIn is { } cutInSection && cutInSection.TryGetProperty("passedHit", out _)
            ? JsonFile.Positive(cutIn, "stepOut.cutIn.passedHit", problems)
            : 0f;
        if (!(pastGrace <= gap && gap <= loose) && problems.Count == 0)
        {
            problems.Add("stepOut.cutIn: pastGraceHit, gapHit and looseHit must not decrease in that order");
        }

        return new(holdTicks, pastGrace, gap, loose, miss, passed);
    }

    /// <summary>Reads the <c>ripple</c> object, which a tuning file may leave out.</summary>
    private static RippleTuning? ReadRipple(JsonElement root, ZoneLimits zones, List<string> problems)
    {
        if (!root.TryGetProperty("ripple", out _))
        {
            return null;
        }

        var ripple = JsonFile.Section(root, "ripple", problems);
        var service = ReadTicks(ripple, "ripple.serviceTicks", problems);
        var reaction = ReadTicks(ripple, "ripple.reactionTicks", problems);
        var spacingSection = JsonFile.Section(ripple, "ripple.spacingMeters", problems);
        var spacing = new MeterRange(
            JsonFile.Positive(spacingSection, "ripple.spacingMeters.min", problems),
            JsonFile.Positive(spacingSection, "ripple.spacingMeters.max", problems));
        if (!(zones.BumpBelow <= spacing.Min && spacing.Min <= spacing.Max && spacing.Max < zones.LooseBelow) && problems.Count == 0)
        {
            problems.Add("ripple.spacingMeters: min must be from zones.bumpBelowMeters up, and max from min up to below zones.looseBelowMeters");
        }

        return new(
            service,
            reaction,
            spacing,
            JsonFile.Positive(ripple, "ripple.noticeMeters", problems),
            JsonFile.Positive(ripple, "ripple.leaveMeters", problems));
    }

    private static TickRange ReadTicks(JsonElement? parent, string path, List<string> problems)
    {
        var section = JsonFile.Section(parent, path, problems);
        var range = new TickRange(JsonFile.Integer(section, $"{path}.min", problems), JsonFile.Integer(section, $"{path}.max", problems));
        if (!(range.Min >= 0 && range.Min <= range.Max && range.Max <= MaxDurationTicks) && problems.Count == 0)
        {
            problems.Add(JsonFile.Invariant($"{path}: min must be from 0 up, and max from min up to {MaxDurationTicks}"));
        }

        return range;
    }

    private static PatienceTuning ReadPatience(JsonElement root, List<string> problems)
    {
        var patience = JsonFile.Section(root, "patience", problems);
        var stages = JsonFile.Section(patience, "patience.stages", problems);
        var restlessBelow = JsonFile.Positive(stages, "patience.stages.restlessBelow", problems);
        var annoyedBelow = JsonFile.Positive(stages, "patience.stages.annoyedBelow", problems);
        var confrontingBelow = JsonFile.Positive(stages, "patience.stages.confrontingBelow", problems);
        var fedUpBelow = JsonFile.Positive(stages, "patience.stages.fedUpBelow", problems);
        var recoverMargin = JsonFile.Positive(stages, "patience.stages.recoverMargin", problems);
        if (!(fedUpBelow < confrontingBelow && confrontingBelow < annoyedBelow && annoyedBelow < restlessBelow && restlessBelow < PatienceTuning.Full)
            && problems.Count == 0)
        {
            problems.Add(JsonFile.Invariant($"patience.stages: fedUpBelow, confrontingBelow, annoyedBelow and restlessBelow must increase in that order, below {PatienceTuning.Full}"));
        }

        return new(
            new StageLimits(restlessBelow, annoyedBelow, confrontingBelow, fedUpBelow, recoverMargin),
            JsonFile.Positive(patience, "patience.gapDrainPerSecond", problems),
            JsonFile.Positive(patience, "patience.tightRecoveryPerSecond", problems),
            JsonFile.Positive(patience, "patience.bumpHit", problems));
    }
}
