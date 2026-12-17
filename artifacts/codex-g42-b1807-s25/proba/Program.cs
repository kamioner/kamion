using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using W = Game.Gameplay.BulkFillClock.Window;
using S = Game.Gameplay.BulkFillClock.Status;

int count = 0;
void Check(F? declared, long target, W[] windows, S state, long? second = null, long? kg = null)
{
    var result = BulkFillClock.Calculate(declared, target, windows);
    Console.WriteLine($"{declared?.ToString() ?? "null"} | {target} kg | { (windows == null ? "null" : string.Join(", ", Array.ConvertAll(windows, w => $"[{w.StartSecond},{w.EndSecond}) {w.KgPerSecond}"))) } | {result.State} | s={result.CompletionSecond} kg={result.RemainingKg}");
    if (result != (state, second, kg)) throw new Exception($"Expected {(state, second, kg)}");
    count++;
}

Console.WriteLine("WORKING_VALUE | okna [s,s) kg/s");
W[] schedule = { new(2,5,2), new(5,7,0), new(10,12,4) };
const F bulk = F.LooseBulk;
foreach (long target in new long[] { 6, 11, 17 })
{
    Check(null, target, schedule, S.Unknown);
    Check(F.None, target, schedule, S.Incompatible);
}
Check(bulk, 6, schedule, S.Complete, 5, 0);
Check(bulk, 11, schedule, S.Complete, 12, 0);
Check(bulk, 17, schedule, S.Incomplete, null, 3);
Check(bulk, 7, schedule, S.Complete, 11, 0);
Check(bulk, 7, new W[]{new(1,5,0)}, S.Incomplete, null, 7);
Check(bulk, 7, Array.Empty<W>(), S.Incomplete, null, 7);
Check(null, 0, null, S.Unknown);
Check(F.None, 0, null, S.Incompatible);
Check((F)8, 1, schedule, S.Unknown);
Check(bulk, 0, schedule, S.InvalidInput);
Check(bulk, 1, null, S.InvalidInput);
foreach (W bad in new W[]{new(-1,1,1), new(1,1,1), new(2,1,1), new(0,1,-1)})
    Check(bulk, 1, new[]{bad}, S.InvalidInput);
Check(bulk, 1, new W[]{new(1,3,1),new(2,4,1)}, S.InvalidInput);
Check(bulk, 1, new W[]{new(3,4,1),new(0,2,1)}, S.InvalidInput);
const long max = long.MaxValue;
Check(bulk, max, new W[]{new(0,max,max)}, S.Complete, 1, 0);
Check(bulk, max, new W[]{new(0,max-1,1),new(max-1,max,1)}, S.Complete, max, 0);
Console.WriteLine($"PASS {count}");
