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
var checks = new Game.Tests.EditMode.B1913Tests();
checks.DeclarationGatesPricing();
checks.PricesDistinctDamagePerCrate();
checks.UnknownAfterCapAndOrdinalOrdering();
checks.RejectsInvalidInput();
checks.CapsBeforeSummingAndChecksBothTotals();
var crates = Array.ConvertAll(inputs, x => new CrateDamageCredit.Crate(x.Item1,x.Item2,x.Item3));
foreach (var declaration in new F?[]{null,F.None,F.Pallets})
{
    var r = CrateDamageCredit.Calculate(declaration, crates, new System.Collections.Generic.Dictionary<string,long>{{"p",200},{"r",250}});
    Console.WriteLine($"B1913 {r.Status}: potrącono={r.DeductedGr?.ToString() ?? "-"} zwrot={r.RefundGr?.ToString() ?? "-"} wyjaśnić={string.Join(",",r.ReviewIds)}");
    foreach (var row in r.Priced) Console.WriteLine(row);
}
Console.WriteLine("PASS 5");

static class Assert
{
    public static void IsTrue(bool ok)
    {
        if (!ok) throw new Exception("Assertion failed");
    }
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { return; }
        throw new Exception("Expected " + typeof(T));
    }
}
