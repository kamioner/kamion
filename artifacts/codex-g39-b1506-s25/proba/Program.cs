using System;
using Game.Gameplay;

// WORKING_VALUE
foreach (var (length, width, dl, dw, fits) in new[] {
    (13d, 3d, 0d, 0.5, false), (13d, 3.5d, 0d, 0d, true), (12d, 4d, 1d, 0d, false),
    (11d, 3d, 2d, 0.5, false), (3.5d, 13d, 9.5, 0d, false), (14d, 4d, 0d, 0d, true) })
{
    bool baseline = TruckBayFit.Fits(length, width, 12, 2.5, 1);
    var r = BayShortfall.Calculate(length, width, 12, 2.5, 1);
    Console.WriteLine(FormattableString.Invariant($"WORKING_VALUE bay={length}x{width} truck=12x2.5 margin=1 before={baseline} after={r.Fits} min={r.MinimumLength}x{r.MinimumWidth} missing={r.LengthShortfall}x{r.WidthShortfall}"));
    if (baseline != fits || r.Fits != baseline || r.MinimumLength != 13 || r.MinimumWidth != 3.5 ||
        r.LengthShortfall != dl || r.WidthShortfall != dw) throw new Exception("BayShortfall");
}
if (!BayShortfall.Calculate(12, 2.5, 12, 2.5, 0).Fits) throw new Exception("Zero margin");

static void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
Reject<ArgumentNullException>(() => BayShortfall.Calculate(null, 3, 12, 2, 1));
Reject<ArgumentNullException>(() => BayShortfall.Calculate(13, 3, 12, 2, null));
Reject<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 0, 12, 2, 1));
Reject<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, -1, 2, 1));
Reject<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, 12, double.NaN, 1));
Reject<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(double.PositiveInfinity, 3, 12, 2, 1));
Reject<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, 12, 2, -1));
Reject<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, double.MaxValue, 2, double.MaxValue));
Console.WriteLine("PASS 6 comparisons, zero margin, 8 invalid inputs");
