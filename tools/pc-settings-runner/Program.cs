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
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: PcSettingsRunner verify <artifacts-directory>");
            return 2;
        }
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
            case "keep":
            case "timeout":
            case "revert":
                Decide(command);
                return 0;
            case "restart":
                PcSettingsRuntime.ApplyAtStartup(false, false);
                var settings = PcSettingsRuntime.Current;
                Console.WriteLine("restart=" + Display(PcSettingsRuntime.ReadCurrentDisplay()) +
                                  " fps=" + Application.targetFrameRate + " hud=" + settings.hudScale +
                                  " volume=" + AudioListener.volume);
                return 0;
            case "verify":
                RunInterrupted();
                RunDecision("keep", "1280x720 borderless", "1280x720 borderless");
                RunDecision("timeout", "1600x900 windowed", "1600x900 windowed");
                RunDecision("revert", "1440x810 windowed", "1600x900 windowed");
                Console.WriteLine("PASS 4/4");
                return 0;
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

    static void RunInterrupted()
    {
        var store = Seed("after-kill");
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
        CheckRestart(store, "1600x900 windowed");
    }

    static void Decide(string command)
    {
        PcSettingsRuntime.ApplyAtStartup(false, false);
        // Simulate a live window resize after startup. Revert must restore this window, while restart uses the file.
        if (command == "revert") Screen.SetResolution(1440, 810, FullScreenMode.Windowed);
        var originalWindow = PcSettingsRuntime.ReadCurrentDisplay();
        var confirmed = PcSettingsRuntime.Current.display.Clone();
        var proposal = ApplyProposal();
        var store = PcSettingsRuntime.Store;
        string beforeDecision = File.ReadAllText(store.FilePath);
        Check(store.Load(out _).display.SameAs(confirmed), "Preview leaked to disk");
        Check(PcSettingsRuntime.Current.display.SameAs(confirmed), "Preview leaked to Current");
        Check(Display(PcSettingsRuntime.ReadCurrentDisplay()) == Display(proposal), "Window did not enter preview");

        var timer = new DisplayConfirmTimer();
        timer.Start();
        if (command == "keep")
        {
            Check(PcSettingsRuntime.CommitDisplay(proposal), "Could not save confirmation");
            timer.Keep();
            Check(timer.Current == DisplayConfirmTimer.State.Kept, "Timer did not accept confirmation");
            Check(store.Load(out _).display.SameAs(proposal), "Confirmed display was not saved");
        }
        else
        {
            if (command == "timeout")
            {
                Check(!timer.Tick(timer.Seconds - 1), "Timer expired early");
                Check(timer.Tick(1), "Timer failed to expire");
            }
            else timer.Revert();
            PcSettingsRuntime.ApplyDisplay(originalWindow);
            Check(timer.Current == DisplayConfirmTimer.State.Reverted, "Timer did not revert");
            Check(PcSettingsRuntime.ReadCurrentDisplay().SameAs(originalWindow), "Window did not revert");
            Check(File.ReadAllText(store.FilePath) == beforeDecision, "Revert rewrote the settings file");
        }
        Console.WriteLine("decision=" + command + " window=" + Display(PcSettingsRuntime.ReadCurrentDisplay()));
    }

    static void RunDecision(string command, string window, string restartDisplay)
    {
        var store = Seed("after-" + command);
        using var child = Start(command, store.Directory);
        string state = ReadLine(child);
        Wait(child);
        Check(child.ExitCode == 0, "Decision failed: " + command);
        Check(state == "decision=" + command + " window=" + window, state);
        Console.WriteLine(state);
        CheckRestart(store, restartDisplay);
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
