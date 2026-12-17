using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var crates = new (string Id, string Type, string[] Defects)[] {
    ("e","t",Array.Empty<string>()), ("d","T",Array.Empty<string>()),
    ("c","T",new[]{"r"}), ("b","T",new[]{"x","r"}),
    ("a","T",new[]{"x","r","n"})
};
Console.WriteLine("WORKING_VALUE P/T r=Repair n=Reject");
foreach (var c in crates) Console.WriteLine($"{c.Id} {c.Type} [{string.Join(",", c.Defects)}]");
foreach (F? f in new F?[]{null,F.None,F.Pallets})
{
    var status = CargoFit.Check(F.Pallets,f).Status;
    Console.WriteLine($"{f?.ToString() ?? "null"}: {status}, grades=0");
}
