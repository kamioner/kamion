using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE gross Z/K@100=20000 kg, limit 10 s");
foreach (var c in new (string Name, F? Feature, string Tares)[] {
    ("selection", F.LooseBulk, "Z/K@95=8000,Z/k@99=9000,z/K@98=9000,Z/K@92=8100,Z/K@100=9000,Z/K@101=9000"),
    ("foreign", F.LooseBulk, "Z/X@99=9000"),
    ("boundary", F.LooseBulk, "Z/K@90=8500"),
    ("expired", F.LooseBulk, "Z/K@89=8500"),
    ("tie", F.LooseBulk, "Z/K@99=8000,Z/K@99=8100"),
    ("negative", F.LooseBulk, "Z/K@98=8000,Z/K@99=20001"),
    ("unknown", null, "Z/K@95=8000"),
    ("none", F.None, "Z/K@95=8000")
})
{
    Console.Write($"{c.Name} {c.Feature?.ToString() ?? "null"} {c.Tares} => ");
    Console.WriteLine(CargoFit.Check(F.LooseBulk, c.Feature).Status);
}
