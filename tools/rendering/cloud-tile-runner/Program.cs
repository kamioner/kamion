using System;
using System.IO;
using Game.Rendering;
using UnityEngine;

static class Program
{
    // EPSG:2180 origins from Data/Regions/{dk65-02,dk65-03,dk65-04}/region.yaml.
    static readonly Tile A = new("A", 769803, 598271, 959);
    static readonly Tile B = new("B", 767755, 598271, 958);
    static readonly Tile C = new("C", 767755, 600319, 960);

    static void Main(string[] args)
    {
        using var csv = new StreamWriter(args[0]);
        csv.WriteLine("route,half,wall_s,game_s,event,phase,coverage");
        foreach (var tile in new[] { A, B, C })
            Check(PhotographicClouds.TilePhase(tile.East, tile.North) == tile.Phase, tile.Name);

        foreach (var target in new[] { C, A })
        {
            Trace(csv, target, early: true);
            Trace(csv, target, early: false);
        }

        Time.time = 0f;
        var env = new EnvironmentLighting();
        Check(Read(env) == (null, 1f), "uninitialized phase");
        Set(env, A, fade: true);
        Check(Read(env) == (A.Phase, 1f), "first tile with fade enabled");
        Set(env, B, fade: true);
        Set(env, C, fade: false);
        Check(Read(env) == (C.Phase, 1f), "immediate selection for static QA");
        Console.WriteLine("PASS 4/4 traces and initialization / static QA checks");
    }

    static void Trace(StreamWriter csv, Tile target, bool early)
    {
        const float firstRebase = 1f;
        const float pauseDuration = 2f;
        const int ticksPerSecond = 128;
        float secondRebase = early ? 2f : 4f;
        float pauseStart = secondRebase + (early ? 1f : 3f);
        float pauseEnd = pauseStart + pauseDuration;
        Tile previous = early ? A : B;
        string route = $"AB{target.Name}";
        string half = early ? "first" : "second";
        string scenario = $"{route}/{half}";

        var env = new EnvironmentLighting();
        Time.time = 0f;
        Set(env, A, fade: false);
        for (int tick = 0; tick <= 11 * ticksPerSecond; tick++)
        {
            float wall = (float)tick / ticksPerSecond;
            Time.time = wall - Math.Clamp(wall - pauseStart, 0f, pauseDuration);
            string marker = "sample";
            if (wall == firstRebase || wall == secondRebase)
            {
                var before = Read(env);
                Record(wall, "before", before);
                Set(env, wall == firstRebase ? B : target, fade: true);
                Check(Read(env) == before, $"{scenario}: rebase discontinuity at {wall}");
                marker = "after";
            }
            if (wall == pauseStart || wall == pauseEnd)
                marker = wall == pauseStart ? "pause" : "resume";
            if (wall == pauseEnd)
                Set(env, target, fade: true); // A repeated notification must preserve the fade.

            var actual = Read(env);
            var expected = Time.time < firstRebase ? (A.Phase, 1.0)
                : Time.time < secondRebase ? Expected(A, B, 1.0, Time.time - firstRebase)
                : Expected(previous, target, 0.5, Time.time - secondRebase);
            Check(actual.Phase == expected.Item1 && Math.Abs(actual.Weight - expected.Item2) <= 1e-6,
                $"{scenario} at game={Time.time}: got {actual}, expected {expected}");
            if (Time.time == secondRebase + 2f)
                Check(actual == (target.Phase, 0f), $"{scenario}: zero at the phase boundary");
            if (Time.time >= secondRebase + 4f)
                Check(actual == (target.Phase, 1f), $"{scenario}: final phase or coverage");
            Record(wall, marker, actual);
        }
        Console.WriteLine($"{scenario}: PASS, 0.5 → 0.5 at rebase, 0 at swap, final {target.Phase}/1, pause {pauseStart}–{pauseEnd} s");

        void Record(float wall, string marker, (int? Phase, float Weight) sample) =>
            csv.WriteLine(FormattableString.Invariant(
                $"{route},{half},{wall:R},{Time.time:R},{marker},{sample.Phase},{sample.Weight:R}"));
    }

    static (int, double) Expected(Tile from, Tile target, double initial, double elapsed)
    {
        // ADR 0332: two 2 s halves, with the photo replaced at zero coverage.
        if (elapsed < 2)
            return (from.Phase, initial * Rise(1 - elapsed / 2));
        return (target.Phase, Rise(Math.Min(1, (elapsed - 2) / 2)));
    }

    static double Rise(double x) => x * x * (3 - 2 * x);

    static void Set(EnvironmentLighting env, Tile tile, bool fade) =>
        env.SetCloudTile(tile.East, tile.North, fade);

    static (int? Phase, float Weight) Read(EnvironmentLighting env)
    {
        int? phase = env.CloudTilePhase(out float weight);
        return (phase, weight);
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    readonly record struct Tile(string Name, double East, double North, int Phase);
}
