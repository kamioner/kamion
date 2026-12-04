using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Vehicle.Runtime;
using UnityEngine;

static class Program
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    const int Frames = 96, FirstShift = 8, MainShift = 40;

    enum Scenario { Still, Rebase, Translation, Rotation }
    enum Motion { None, Translate, Rotate }
    enum Shifts { None, Test }

    static Action Callback(RenderTextureMirror mirror, string name) =>
        (Action)typeof(RenderTextureMirror).GetMethod(name, Instance).CreateDelegate(typeof(Action), mirror);

    static int Listeners() =>
        (typeof(FloatingOrigin).GetField("Moved", Static).GetValue(null) as Delegate)?.GetInvocationList().Length ?? 0;

    static (bool Standing, int Mask)[] Run(Scenario scenario, bool fixedVersion)
    {
        Motion motion = scenario == Scenario.Translation ? Motion.Translate :
            scenario == Scenario.Rotation ? Motion.Rotate : Motion.None;
        Shifts shifts = scenario == Scenario.Still ? Shifts.None : Shifts.Test;

        var mirrors = new RenderTextureMirror[6];
        var sample = new Action[mirrors.Length];
        for (int i = 0; i < mirrors.Length; i++)
        {
            mirrors[i] = new RenderTextureMirror { phase = i, main = i < 2, r46Class = i < 2 ? 2 : i < 4 ? 4 : i + 1 };
            Callback(mirrors[i], "OnEnable")();
            sample[i] = Callback(mirrors[i], "SampleMotion");
            typeof(RenderTextureMirror).GetField("m_Candidate", Instance).SetValue(mirrors[i], true);
        }
        Check(Listeners() == (fixedVersion ? mirrors.Length : 0), "subscriptions after enable");

        var disable = Callback(mirrors[5], "OnDisable");
        disable();
        Check(Listeners() == (fixedVersion ? mirrors.Length - 1 : 0), "subscription removed on disable");
        Callback(mirrors[5], "OnEnable")();
        Check(Listeners() == (fixedVersion ? mirrors.Length : 0), "one subscription after re-enable");

        // Start each sequence with independent motion history and schedule debt.
        typeof(RenderTextureMirror).GetField("s_StandingFor", Static).SetValue(null, 0f);
        typeof(RenderTextureMirror).GetField("s_MotionFrame", Static).SetValue(null, -1);
        typeof(RenderTextureMirror).GetProperty("Standing").SetValue(null, false);
        RenderTextureMirror.ForceRender = true;
        Time.deltaTime = 1f / 60f;

        var output = new (bool Standing, int Mask)[Frames];
        var originOffset = new Vector3();
        var travel = new Vector3();
        var forward = new Vector3(0, 0, 1);

        void Shift(Vector3 offset)
        {
            originOffset += offset;
            foreach (var m in mirrors) m.transform.position += offset;
            FloatingOrigin.Notify(offset);
        }

        for (int frame = 0; frame < Frames; frame++)
        {
            Time.frameCount = frame;
            if (shifts == Shifts.Test && frame == FirstShift)
                Shift(new Vector3(-2048, 0, 0));
            if (shifts == Shifts.Test && frame == MainShift)
            {
                Shift(new Vector3(0, 0, 2048));
                Shift(new Vector3(2048, 0, 0));
            }
            if (frame == MainShift)
            {
                if (motion == Motion.Translate) travel = new Vector3(0.125f, 0, 0);
                if (motion == Motion.Rotate) forward = new Vector3(0.6f, 0, 0.8f);
            }

            // Alternate which camera contributes to the shared standing state.
            for (int i = 0; i < mirrors.Length; i++)
            {
                int index = (frame + i) % mirrors.Length;
                mirrors[index].transform.position = new Vector3(512f + index * 0.25f, 2f, -256f) + originOffset + travel;
                mirrors[index].transform.forward = forward;
                sample[index]();
            }
            RenderTextureMirror.Schedule();
            int mask = 0;
            foreach (var m in mirrors)
                if (m.LastRenderFrame == frame) mask |= 1 << m.phase;
            output[frame] = (RenderTextureMirror.Standing, mask);
        }
        foreach (var m in mirrors) Callback(m, "OnDisable")();
        Check(Listeners() == 0, "no listeners after teardown");
        return output;
    }

    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }

    static void Main(string[] args)
    {
        bool fixedVersion = args[0] == "po";
        var still = Run(Scenario.Still, fixedVersion);
        var rebase = Run(Scenario.Rebase, fixedVersion);
        var translation = Run(Scenario.Translation, fixedVersion);
        var rotation = Run(Scenario.Rotation, fixedVersion);
        var frames = Enumerable.Range(0, Frames).ToArray();
        int standingChanges = frames.Count(i => still[i].Standing != rebase[i].Standing);
        int maskChanges = frames.Count(i => still[i].Mask != rebase[i].Mask);
        Check(still[MainShift].Standing, "the control must be standing at the main rebase");
        Check(fixedVersion ? standingChanges == 0 && maskChanges == 0 : standingChanges > 0 && maskChanges > 0,
            "stationary rebase compared to the control");
        foreach (var (run, name) in new[] { (translation, "translation"), (rotation, "rotation") })
        {
            Check(!run[MainShift].Standing && run[MainShift].Mask != still[MainShift].Mask, name + " changes the decision");
            Check(run[Frames - 1].Standing, name + ": standing returns after stopping");
        }
        Console.WriteLine($"{args[0]}: standing differences = {standingChanges}/{Frames}; render-mask differences = {maskChanges}/{Frames}");
        Console.WriteLine($"First stationary frame: control={Array.FindIndex(still, f => f.Standing)} shifted={Array.FindIndex(rebase, f => f.Standing)}");
        Console.WriteLine($"Frame {MainShift}: control={still[MainShift]}, rebase={rebase[MainShift]}, translation={translation[MainShift]}, rotation={rotation[MainShift]}");
        Console.WriteLine($"Listeners after final teardown: {Listeners()}");
        using var file = new StreamWriter(args[1]);
        file.WriteLine("frame,still,still_mask,rebase,rebase_mask,translation,translation_mask,rotation,rotation_mask");
        foreach (int i in frames)
            file.WriteLine($"{i},{AsCsv(still[i])},{AsCsv(rebase[i])},{AsCsv(translation[i])},{AsCsv(rotation[i])}");
    }

    static string AsCsv((bool Standing, int Mask) sample) => $"{(sample.Standing ? 1 : 0)},{sample.Mask}";
}
