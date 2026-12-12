using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Game.Controls;
using Game.Rendering;
using Game.UI.CabDisplays;

// Run from the repository root. The fixture starts at LP_Clear.clockHour and runs at 1:1.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length != 1) throw new ArgumentException("Supply the output directory.");
Directory.CreateDirectory(args[0]);
var clear = Load("Clear");
var overcast = Load("Overcast");
var dusk = Load("Dusk");
var night = Load("Night");
float summerHour = RegionalDuskHour("knyszyn-w");

// Fixed QA: repeat each calculation in reverse order, using only the fixed inputs.
var qa = new[] { clear, overcast, dusk, dusk with { Id = "Dusk_knyszyn-w", Hour = summerHour }, night };
var expectedBase = new[] { .4f, .4f, .4f, .05f, .05f };
var expectedEffective = new[] { 0f, 0f, .4f, .05f, .05f };
var initial = qa.Select(QaRow).ToArray();
using (var csv = File.CreateText(Path.Combine(args[0], "qa.csv")))
{
    csv.WriteLine("preset,office_hour,fixed_cab_minute,sun_elevation,office_base,office_effective");
    foreach (int i in Enumerable.Range(0, qa.Length).Reverse())
    {
        Near("QA repeat", QaRow(qa[i]) == initial[i] ? 1 : 0, 1);
        Near("QA base", NightWindows.OfficeShareAtHour(qa[i].Hour), expectedBase[i]);
        Near("QA effective", Effective(qa[i].Hour, qa[i].Elevation), expectedEffective[i]);
        csv.WriteLine(initial[i]);
    }
}

const int hour = 3600, minute = 60;
const int presetSwitch = 6 * hour, pauseStart = 7 * hour, pauseLength = 10 * minute;
int start = (int)Math.Round(clear.Hour * 60);
var baseline = new GameClock();
int baselineAtPause = -1;
using var trace = File.CreateText(Path.Combine(args[0], "timeline.csv"));
trace.WriteLine("event,wall_s,sim_s,cab_before_min,office_before_hour,base_before,effective_before,cab_contract_min,office_contract_hour,base_contract,effective_contract,sun_contract_deg,preset");
for (int wall = 0; wall <= 12 * hour + pauseLength + minute; wall++)
{
    int sim = wall - Math.Clamp(wall - pauseStart, 0, pauseLength);
    bool paused = wall > pauseStart && wall <= pauseStart + pauseLength;
    int dt = paused || wall == 0 ? 0 : 1;
    var preset = wall < presetSwitch ? clear : dusk;
    // Runtime has no such switch in the normal driving UI. Inject it as a SetPreset call between samples.
    int currentCab = baseline.Advance(dt, SolarClock.LocalMinutes(preset.Elevation, preset.Azimuth));
    double sharedMinute = (start + sim / 60.0) % 1440;
    float sharedHour = (float)(sharedMinute / 60);
    float elevation = SolarFixture(start + sim / 60.0);
    float currentShare = Effective(preset.Hour, preset.Elevation);
    float targetShare = Effective(sharedHour, elevation);
    string label = wall switch
    {
        0 => "start", 4 * hour => "work", 5 * hour => "17:00",
        presetSwitch - 1 => "before_switch", presetSwitch => "switch",
        pauseStart => "pause_start", pauseStart + pauseLength => "pause_end",
        pauseStart + pauseLength + 1 => "resume", _ => null
    };
    label ??= sim switch
    {
        7 * hour + 30 * minute => "19:30", 9 * hour => "evening",
        12 * hour - minute => "23:59", 12 * hour => "midnight", 12 * hour + minute => "00:01", _ => null
    };
    switch (label)
    {
        case "work": Near(label, sharedMinute, 960); Near(label, NightWindows.OfficeShareAtHour(sharedHour), .4); break;
        case "17:00": Near(label, sharedMinute, 1020); Near(label, targetShare, 0); break;
        case "before_switch": Near(label, sharedMinute, 1080 - 1.0 / 60); break;
        case "switch":
            Near(label, currentCab, 1220); Near(label, currentShare, .4);
            Near(label, sharedMinute, 1080); Near(label, targetShare, .125); break;
        case "pause_start":
            baselineAtPause = currentCab;
            Near(label, sharedMinute, 1140); Near(label, targetShare, .1); break;
        case "pause_end":
            Near(label, currentCab, baselineAtPause);
            Near(label, sharedMinute, 1140); Near(label, targetShare, .1); break;
        case "resume": Near(label, sharedMinute, 1140 + 1.0 / 60); break;
        case "19:30": Near(label, sharedMinute, 1170); Near(label, targetShare, .05); break;
        case "23:59": Near(label, sharedMinute, 1439); Near(label, targetShare, .05); break;
        case "midnight": Near(label, sharedMinute, 0); Near(label, targetShare, .05); break;
        case "00:01": Near(label, sharedMinute, 1); Near(label, targetShare, .05); break;
    }
    if (wall % minute == 0 || label != null)
        trace.WriteLine($"{label},{wall},{sim},{currentCab},{preset.Hour:F6},{NightWindows.OfficeShareAtHour(preset.Hour):F6},{currentShare:F6}," +
            $"{sharedMinute:F6},{sharedHour:F6},{NightWindows.OfficeShareAtHour(sharedHour):F6},{targetShare:F6},{elevation:F6},{preset.Id}");
}
using (var offices = new StreamWriter(Path.Combine(args[0], "offices.csv")))
{
    offices.WriteLine("elapsed_minutes,cab_minute,office_hour,preset_share,session_share");
    var cab = new GameClock();
    const int anchor = 17 * 60;
    double previous = 0;
    foreach (var (elapsed, expected) in new (double, double)[] {
        (0,.4), (60,.25), (60.5,.24875), (60.5,.24875), (120,.1), (150,.05), (180,.05),
        (419,.05), (420,.05), (421,.05), (840,.05), (870,.225), (900,.4) })
    {
        int display = cab.Advance((elapsed - previous) * 60, anchor);
        previous = elapsed;
        float officeHour = NightWindows.OfficeHour(cab.Minutes, summerHour);
        float fixedHour = NightWindows.OfficeHour(null, summerHour);
        var share = Effective(officeHour, dusk.Elevation);
        Near("cab", display, (int)(anchor + elapsed) % 1440);
        Near("office minutes", officeHour, ((anchor + elapsed) % 1440) / 60);
        Near("fixed QA", fixedHour, 21);
        Near("office", share, expected);
        offices.WriteLine($"{elapsed},{display},{officeHour:F6},{Effective(fixedHour,dusk.Elevation):F6},{share:F6}");
    }
}
Console.WriteLine("PASS: offices at fixed dusk, fractional minutes, pause, midnight and morning.");
Console.WriteLine("PASS: fixed QA and long-drive assertions (switch, pause, evening and midnight).");

static float Effective(float hour, float elevation) => NightWindows.BaseShares(elevation, hour).y * NightWindows.SwitchOn(elevation);
static string QaRow(Preset p) => $"{p.Id},{p.Hour:F6},{SolarClock.LocalMinutes(p.Elevation, p.Azimuth)},{p.Elevation:F1}," +
    $"{NightWindows.OfficeShareAtHour(p.Hour):F6},{Effective(p.Hour, p.Elevation):F6}";

// Synthetic points for the arithmetic check only. Between points interpolate in simulation time.
static float SolarFixture(double localMinute)
{
    ReadOnlySpan<(int Minute, float Elevation)> points = [(720, 42), (1020, 4), (1080, 1), (1140, -2), (1170, -6), (1260, -8), (1441, -8)];
    for (int i = 1; i < points.Length; i++)
    {
        var a = points[i - 1];
        var b = points[i];
        if (localMinute <= b.Minute)
            return a.Elevation + (b.Elevation - a.Elevation) * (float)((localMinute - a.Minute) / (b.Minute - a.Minute));
    }
    throw new ArgumentOutOfRangeException(nameof(localMinute));
}

static void Near(string label, double actual, double expected)
{
    if (!double.IsFinite(actual) || Math.Abs(actual - expected) > 1e-5)
        throw new InvalidOperationException($"{label}: expected {expected:G9}, got {actual:G9}");
}

static Preset Load(string id)
{
    string contents = File.ReadAllText($"game/Assets/_Project/Rendering/Settings/Lighting/LP_{id}.asset");
    float Field(string field) => float.Parse(Regex.Match(contents, $@"(?m)^  {field}: ([^\r\n]+)").Groups[1].Value);
    return new(id, Field("clockHour"), Field("sunElevationDeg"), Field("sunAzimuthDeg"));
}

static float RegionalDuskHour(string region)
{
    using var data = JsonDocument.Parse(File.ReadAllText("Data/Regions/lighting_profiles.json"));
    return data.RootElement.GetProperty("profiles").EnumerateArray()
        .Where(p => p.GetProperty("regions").EnumerateArray().Any(r => r.GetString() == region))
        .Where(p => p.TryGetProperty("duskClockHour", out _))
        .Last().GetProperty("duskClockHour").GetSingle();
}

readonly record struct Preset(string Id, float Hour, float Elevation, float Azimuth);
