using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var layout = new (string id, int x, int y, int w, int d)[] {
    ("cel", 50, 80, 50, 20), ("za", 50, 100, 50, 20),
    ("blisko", 99, 60, 30, 20), ("bok", 0, 0, 50, 20), ("drzwi", 50, 0, 20, 20)
};
Console.WriteLine("WORKING_VALUE 150x120 mm, cel, (ID,x,y,w,d) " + string.Join(" ", layout));
foreach (var declared in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} -> {fit.Status}, missing=[{string.Join(",", fit.Missing)}]");
}
