using System;
using System.Linq;
using static Game.Gameplay.ChillTraceGaps;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE [10,40) s, validity 5 s, temperature -15 x 0.1 C");
foreach (Feature? declared in new Feature?[] { null, Feature.None, Feature.Refrigeration })
foreach (int[] times in new[] { new[] { 30, 8, 12, 17, 12, 40 }, Array.Empty<int>(), new[] { 10, 15, 20, 25, 30, 35 }, new[] { 5, 39 } })
{
    var status = Check(Feature.Refrigeration, declared).Status;

    var samples = times.Select(t => new Sample(t, -15)).ToArray();
    var copy = samples.ToArray();
    var result = Find(declared, 10, 40, 5, samples);
    var gaps = string.Join(" ", result.Gaps.Select(g => $"[{g.Start},{g.End})"));
    Console.WriteLine($"{declared?.ToString() ?? "null"} [{string.Join(",", times)}] => {result.Status} gaps={gaps}");
    var expected = declared != Feature.Refrigeration ? "" : times.Length switch
    {
        0 => "[10,40)",
        2 => "[10,39)",
        _ => times[0] == 30 ? "[22,30) [35,40)" : ""
    };
    if (result.Status != status || gaps != expected || !samples.SequenceEqual(copy))
        throw new Exception("Trace mismatch");
}

const Feature cold = Feature.Refrigeration;
if (Find(null, -1, 0, 0, null).Status != Verdict.Unknown ||
    Find(Feature.None, -1, 0, 0, null).Status != Verdict.Incompatible ||
    Find(cold, long.MaxValue - 1, long.MaxValue, 5,
        new[] { new Sample(long.MaxValue - 1, 0) }).Gaps.Count != 0)
    throw new Exception("Boundary mismatch");

void Reject(long start, long end, long validity, Sample[] samples)
{
    try { Find(cold, start, end, validity, samples); }
    catch (ArgumentException) { return; }
    throw new Exception("Accepted invalid input");
}
Reject(-1, 1, 1, Array.Empty<Sample>());
Reject(1, 1, 1, Array.Empty<Sample>());
Reject(2, 1, 1, Array.Empty<Sample>());
Reject(0, 1, 0, Array.Empty<Sample>());
Reject(0, 1, 1, null);
Reject(0, 1, 1, new[] { new Sample(-1, 0) });
Console.WriteLine("PASS: scenarios, input order, gate, overflow, validation");
