using System;
using Game.Gameplay;

foreach (var (length, width, fits) in new[] {
    (13d, 3d, false), (13d, 3.5d, true), (12d, 4d, false),
    (11d, 3d, false), (3.5d, 13d, false), (14d, 4d, true) })
{
    bool baseline = TruckBayFit.Fits(length, width, 12, 2.5, 1);
    Console.WriteLine(FormattableString.Invariant($"WORKING_VALUE bay={length}x{width} truck=12x2.5 margin=1 Fits={baseline}"));
    if (baseline != fits) throw new Exception("TruckBayFit");
}
