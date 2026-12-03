using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using Game.Core.Settings;
using Game.UI.Settings;
using UnityEngine;

internal static class Program
{
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string command = args[0];
        Application.persistentDataPath = Path.GetFullPath(args[1]);
        switch (command)
        {
            case "preview-and-wait":
                PcSettingsRuntime.ApplyAtStartup(false, false);
                ApplyProposal();
                Console.WriteLine("preview=" + Display(PcSettingsRuntime.ReadCurrentDisplay()));
                Console.Out.Flush();
                Thread.Sleep(Timeout.Infinite);
                return 1;
            case "restart":
                PcSettingsRuntime.ApplyAtStartup(false, false);
                var settings = PcSettingsRuntime.Current;
                Console.WriteLine("restart=" + Display(PcSettingsRuntime.ReadCurrentDisplay()) +
                                  " fps=" + Application.targetFrameRate + " hud=" + settings.hudScale +
                                  " volume=" + AudioListener.volume);
                return 0;
            case "before":
                return RunInterrupted(expectProposal: true);
            default:
                throw new ArgumentException("Unknown command: " + command);
        }
    }

    static PcSettingsStore Seed(string scenario)
    {
        var path = Path.Combine(Application.persistentDataPath, scenario, Guid.NewGuid().ToString("N"));
        var store = new PcSettingsStore(path);
        var original = PcSettingsData.Defaults();
        original.display.width = 1600;
        original.display.height = 900;
        original.display.mode = WindowModes.Windowed;
        store.Save(original);
        return store;
    }

    static PcDisplaySettings ApplyProposal()
    {
        var proposal = PcSettingsRuntime.Current.Clone();
        proposal.display = new PcDisplaySettings { width = 1280, height = 720, mode = WindowModes.Borderless };
        proposal.fpsCap = 75;
        proposal.hudScale = 1.2f;
        proposal.volumes.master = 0.6f;
        PcSettingsRuntime.Commit(proposal, true);
        return proposal.display;
    }

    static int RunInterrupted(bool expectProposal)
    {
        var store = Seed(expectProposal ? "before" : "after-kill");
        using var preview = Start("preview-and-wait", store.Directory);
        string state;
        try { state = ReadLine(preview); }
        finally
        {
            if (!preview.HasExited) preview.Kill();
            Wait(preview);
        }
        Check(state == "preview=1280x720 borderless", state);
        Console.WriteLine(state);
        Console.WriteLine("terminated-before-decision=true");
        CheckRestart(store, expectProposal ? "1280x720 borderless" : "1600x900 windowed");
        return 0;
    }

    static void CheckRestart(PcSettingsStore store, string display)
    {
        using var restart = Start("restart", store.Directory);
        string state = ReadLine(restart);
        Wait(restart);
        Check(restart.ExitCode == 0, "Restart failed");
        Check(state == "restart=" + display + " fps=75 hud=1.2 volume=0.6", state);
        Console.WriteLine(state);
    }

    static string Display(PcDisplaySettings d) => d.width + "x" + d.height + " " + d.mode;

    static Process Start(string command, string directory)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true };
        start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add(command);
        start.ArgumentList.Add(directory);
        return Process.Start(start);
    }

    static string ReadLine(Process process) =>
        process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)).GetAwaiter().GetResult();

    static void Wait(Process process) => Check(process.WaitForExit(15000), "Child process timed out");

    static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }
}
