using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE capacity=100 kg, truck=60 kg, arrival=10 s");
foreach (var c in new (string name, F? declared, long initial, (long s,long n,long kg)[] moves)[] {
    ("tie", F.LooseBulk, 80, new[]{(10L,2L,40L),(11L,1L,100L),(10L,1L,-30L)}),
    ("empty", F.LooseBulk, 0, Array.Empty<(long,long,long)>()),
    ("peak", F.LooseBulk, 80, new[]{(10L,2L,-30L),(10L,1L,40L)}),
    ("unknown", null, 0, Array.Empty<(long,long,long)>()),
    ("none", F.None, 0, Array.Empty<(long,long,long)>())
}) {
    var fit = CargoFit.Check(F.LooseBulk, c.declared).Status;
    Console.WriteLine($"{c.name} declared={c.declared?.ToString() ?? "null"} initial={c.initial} moves={string.Join(", ", c.moves)} baseline={fit}");
}
