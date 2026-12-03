using System;
using System.Globalization;
using System.IO;
using Game.Vehicle.Runtime;

if (args.Length != 1)
    throw new ArgumentException("Expected a path for the event CSV.");

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args[0] == "--check-timing")
{
    Environment.ExitCode = WiperTimingCheck.Run(Console.Out);
    return;
}

using var output = new StreamWriter(args[0]);
output.WriteLine("scenario,event,t_ms,phase,cycle_ms");
Record("Off", 0, false);
Record("Intermittent", 1, false);
Record("Slow", 2, false);
Record("Fast", 3, false);
Record("FastToOff", 3, true);

void Record(string scenario, int modeSteps, bool switchOff)
{
    const float step = 0.001f;
    var drive = new WiperDrive();
    for (int i = 0; i < modeSteps; i++)
        drive.CycleMode();

    int reversals = 0;
    for (int ms = 0; ms <= 5000; ms++)
    {
        if (switchOff && ms == 200)
        {
            drive.CycleMode();
            Row("switch_off", ms);
        }

        int starts = drive.Starts, parks = drive.Parks;
        float previousPhase = drive.Phase;
        drive.Step(step);
        if (previousPhase < 0.5f && drive.Phase >= 0.5f)
        {
            reversals++;
            Row("reverse", ms);
        }
        if (drive.Parks != parks)
            Row("park", ms);
        if (drive.Starts != starts)
            Row("start", ms);
    }

    switch (scenario)
    {
        case "Off" when drive.Starts == 0 && drive.Parks == 0 && reversals == 0:
        case "FastToOff" when drive.Mode == WiperMode.Off &&
            drive.Starts == 1 && drive.Parks == 1 && reversals == 1 && drive.Phase == 0f:
        case "Intermittent" when drive.Starts >= 2 && drive.Parks >= 2 && reversals >= 2:
        case "Slow" or "Fast" when drive.Starts > 2 && drive.Parks >= 2 && reversals >= 2:
            return;
        default:
            throw new InvalidOperationException($"Unexpected WiperDrive sequence for {scenario}.");
    }

    void Row(string kind, int ms) =>
        output.WriteLine($"{scenario},{kind},{ms},{drive.Phase:R},{drive.CycleSeconds * 1000:R}");
}
