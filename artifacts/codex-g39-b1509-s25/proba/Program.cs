using System;
using System.Linq;
using Game.Gameplay;

var rigs = new[] { ("long", 17d, 2.5), ("short", 11d, 2.5), ("wide", 11d, 2.51) };
var bays = new[] { ("L", 17.5, 3d), ("S", 11.5, 3d) };
const double margin = 0.5;
Console.WriteLine("WORKING_VALUE m: long 17x2.5, short 11x2.5, wide 11x2.51; L 17.5x3, S 11.5x3; margin 0.5; close L");
foreach (var (id, length, width) in rigs)
{
    var fits = bays.Where(b => TruckBayFit.Fits(b.Item2, b.Item3, length, width, margin));
    Console.WriteLine($"Fits {id}: {fits.Count()} -> {fits.Count(b => b.Item1 != "L")}");
}
