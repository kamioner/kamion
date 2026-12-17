using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var inputs = new[] {
    ("C", 800L, new[]{"X","p"}),
    ("B", 300L, new[]{"p","r"}),
    ("A", 500L, new[]{"p","p"})
};
Console.WriteLine("WORKING_VALUE gr: p=200 r=250");
foreach (var (id, deposit, codes) in inputs)
    Console.WriteLine($"{id} {deposit} {string.Join(",", codes)}");
foreach (var declaration in new F?[]{null,F.None,F.Pallets})
    Console.WriteLine($"CargoFit {declaration?.ToString() ?? "null"}: {CargoFit.Check(F.Pallets, declaration).Status}, brak wyceny");
