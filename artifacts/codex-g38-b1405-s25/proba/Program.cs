using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

var offers = new (string Id, F? Required)[] {
    ("mleko", F.Refrigeration), ("palety-chlodzone", F.Pallets | F.Refrigeration),
    ("gotowe", F.None), ("brak", null), ("bit", (F)8), ("jogurt", F.Refrigeration)
};
var expected = new[] { V.Incompatible, V.Incompatible, V.Compatible, V.Unknown, V.Unknown, V.Incompatible };
Console.WriteLine("WORKING_VALUE | declared=None");
for (int i = 0; i < offers.Length; i++)
{
    var o = offers[i];
    var status = CargoFit.Check(o.Required, F.None).Status;
    Console.WriteLine($"{o.Id} | {o.Required?.ToString() ?? "null"} | {status}");
    if (status != expected[i]) throw new Exception(o.Id);
}
