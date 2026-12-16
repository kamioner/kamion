using System;
using Game.Gameplay;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE: tank 100 L, initial 0 L, version null. Inputs L x PLN/L");
var a = QuoteArchive.Capture(100, 0, 10, 6m, null);
var b = QuoteArchive.Capture(100, 0, 10, 6.0001m, null);
var c = QuoteArchive.Capture(100, 0, 12, 5m, null);
Check(a, b, 0.001m);
Check(b, a, -0.001m);
Check(a, c, 0m);
Check(null, a, null);
Check(a, null, null);
Check(null, null, null);

static string Input(QuoteArchive q) => q == null ? "-" : $"{q.AddedLitres}x{q.PricePlnPerLitre}";

static void Check(QuoteArchive first, QuoteArchive second, decimal? delta)
{
    var state = QuoteAvailability.Evaluate(first, second);
    Console.WriteLine($"{Input(first)} | {Input(second)} | base: {state.Comparison} {state.Message}".TrimEnd());
    if (state.Comparison?.CostDeltaPln != delta) throw new Exception("base");
}
