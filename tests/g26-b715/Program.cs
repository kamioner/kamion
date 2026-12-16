using System.Globalization;
using System.Numerics;
using TileLab;
using static TileLab.TileSaveMap;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
// WORKING_VALUE: syntetyczne pakiety, geometria, stacje i tolerancje.
var a = Arc(11, 6);
var b = Arc(82, 24);
var start = new Segment(90, 900, new Sample(0, new(-10, 0, 0)), new Sample(1000, Vector3.Zero));
var mapA = new TileSaveMap(1, "hash-A", [a], a.Id, 0);
var mapB = new TileSaveMap(2, "hash-B", [start, b], start.Id, 200);
var reverse = new TileSaveMap(2, "hash-R", [start, Arc(82, 24, true)], start.Id, 200);
var missing = new TileSaveMap(2, "hash-M", [start], start.Id, 200);

Console.WriteLine($"WORKING_VALUE | A 6 odcinków {a.LengthCm} cm | B 24 odcinki {b.LengthCm} cm");
Console.WriteLine("próba punkt status cm_przed cm_po cm_oczekiwane delta_m zgodny cos");
foreach (bool end in new[] { false, true })
{
    int cm = end ? a.LengthCm : 2300;
    var saved = new Anchor(1, "hash-A", a.Id, cm);
    Check("A→A", saved, mapA, a, mapA, a, 1, "hash-A", Result.Exact);
    var migrated = Check("A→B", saved, mapA, a, mapB, b, 2, "hash-B", Result.Migrated);
    Check("B→A", migrated, mapB, b, mapA, a, 1, "hash-A", Result.Migrated);
    Check("odwrócony", saved, mapA, a, reverse, start, 2, "hash-R", Result.SafeStart);
    Check("brak", saved, mapA, a, missing, start, 2, "hash-M", Result.SafeStart);
}

static Segment Arc(long id, int count, bool reversed = false)
{
    var samples = new Sample[count + 1];
    double metres = 0;
    for (int i = 0; i <= count; i++)
    {
        double angle = (reversed ? count - i : i) * Math.PI / (2 * count);
        var point = new Vector3((float)(40 * Math.Sin(angle)), 0, (float)(40 * (1 - Math.Cos(angle))));
        if (i > 0) metres += Vector3.Distance(samples[i - 1].Point, point);
        samples[i] = new Sample((int)Math.Round(100 * metres), point);
    }
    // Celowo zachowaj klucz przy odwróceniu, by sprawdzić kontrolę geometrii.
    return new Segment(id, 700, samples);
}

static Anchor Check(string label, Anchor saved, TileSaveMap source, Segment from,
    TileSaveMap target, Segment expectedLane, uint version, string hash, Result expected)
{
    bool fallback = expected == Result.SafeStart;
    double progress = (double)saved.StationCm / from.LengthCm;
    int cm = fallback ? 200 : (int)Math.Round(progress * expectedLane.LengthCm);
    from.Evaluate(saved.StationCm, out var before, out var heading);
    expectedLane.Evaluate(cm, out var expectedPoint, out var expectedHeading);
    var status = target.Restore(saved, source, out var actual, out var point, out var forward);
    float delta = Vector3.Distance(before, point);
    float cos = Vector3.Dot(heading, forward);
    string where = saved.StationCm == from.LengthCm ? "koniec" : "łuk";
    Console.WriteLine($"{label} {where} {status} {saved.StationCm} {actual.StationCm} {cm} {delta:F6} {cos > 0} {cos:F6}");
    if (status != expected || actual.Version != version || actual.Hash != hash ||
        actual.SegmentId != expectedLane.Id || actual.StationCm != cm ||
        point != expectedPoint || forward != expectedHeading || (!fallback && !(cos > 0)))
        throw new InvalidOperationException($"{label} {where} oczekiwano {expected}, {hash}, ID {expectedLane.Id}, {cm} cm");
    return actual;
}
