using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE truck 10 x 2 m, margin 1 m");
var bays = new (string id, double length, double width, bool free)[] {
    ("large", 15, 4, true), ("busy", 10, 3, false), ("narrow", 12, 2.5, true),
    ("first", 11, 3, true), ("second", 11, 3, true)
};
foreach (var b in bays)
    Console.WriteLine($"{b.id} {b.length} x {b.width} free={b.free} Fits={TruckBayFit.Fits(b.length,b.width,10,2,1)}");
