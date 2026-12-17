using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

long[] bounds = { 10, 70, 131, 190, 250, 310 };
(long start, long end)[] runs = { (300, 330), (68, 134), (1, 11), (180, 190) };
Console.WriteLine($"WORKING_VALUE granice [{string.Join(",", bounds)}], okresy [od,do) {string.Join(", ", runs)}");
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.Refrigeration })
{
    var status = Check(Feature.Refrigeration, declaration).Status;
    // Model odniesienia sprawdza każdą sekundę małego okna osobno.
    var expected = status == Verdict.Compatible
        ? Enumerable.Range(0, bounds.Length - 1).Select(i =>
            Enumerable.Range((int)bounds[i], (int)(bounds[i+1] - bounds[i]))
                .LongCount(s => runs.Any(r => r.start <= s && s < r.end))).ToArray()
        : Array.Empty<long>();
    long? total = status == Verdict.Compatible ? expected.Sum() : (long?)null;
    Console.WriteLine($"Model {declaration?.ToString() ?? "null"} {status} [{string.Join(",", expected)}] suma {total?.ToString() ?? "brak"}");
    var actual = ChillDailyMinutes.Calculate(declaration, bounds, runs);
    if (actual.Status != status || !actual.DailySeconds.SequenceEqual(expected) || actual.TotalSeconds != total)
        throw new Exception("Rozbieżność z modelem");
    Console.WriteLine($"Raport {actual.Status} [{string.Join(",", actual.DailySeconds)}] suma {actual.TotalSeconds?.ToString() ?? "brak"}");
}

const Feature cold = Feature.Refrigeration;
if (runs[0] != (300L, 330L)) throw new Exception("Zmieniono kolejność");
long[] edges = { 0, 1, long.MaxValue };
var max = ChillDailyMinutes.Calculate(cold, edges, new[] { (0L, 1L), (1L, long.MaxValue) });
var idle = ChillDailyMinutes.Calculate(cold, edges, Array.Empty<(long, long)>());
if (max.TotalSeconds != long.MaxValue || !max.DailySeconds.SequenceEqual(new[] { 1L, long.MaxValue - 1 }) ||
    idle.TotalSeconds != 0 || !idle.DailySeconds.SequenceEqual(new long[] { 0, 0 }))
    throw new Exception("Granice long lub pusty raport");
void Reject(long[] days, (long, long)[] periods)
{
    try { ChillDailyMinutes.Calculate(cold, days, periods); }
    catch (ArgumentException) { return; }
    throw new Exception("Przyjęto wadliwe dane");
}
Reject(bounds, null);
Reject(new long[] { 1, 1 }, runs);
Reject(bounds, new[] { (311L, 314L), (312L, 315L) });
Reject(bounds, new[] { (2L, 2L) });
Reject(bounds, new[] { (long.MinValue, long.MaxValue) });
Console.WriteLine("PASS: model, kolejność, styk, long.MaxValue, brak pracy, walidacja");
