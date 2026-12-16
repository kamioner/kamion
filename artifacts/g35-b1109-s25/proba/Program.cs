using System;
using Game.Gameplay;
using Status = Game.Gameplay.PreviewMarginDelta.Status;

Console.WriteLine("WORKING_VALUE: 100+0 km, 20 l/100 km, 5 PLN/l, opening 1/A=300 1/B=300 (payments PLN)");
static (string OfferId, string VariantId, OfferMargin Margin) Row(string id, decimal pay, decimal? price = 5m)
    => ("1", id, OfferMargin.Calculate(pay, 100, 0, 20, price));

var a = Row("A", 300);
var b = Row("B", 300);
var changed = Row("B", 350);
var unknown = Row("A", 300, null);
var rows = new[] { a, b };

void Check(int selected, int expectedIndex, Status state, decimal? amount,
    params (string OfferId, string VariantId, OfferMargin Margin)[] after)
{
    var key = OfferPreviewReturn.Capture(rows, selected);
    var snapshot = PreviewMarginDelta.Capture(rows, selected);
    int index = key.FindIndex(after);
    var result = snapshot.Compare(after);
    Console.Write($"selected={rows[selected].VariantId} after=");
    foreach (var row in after)
        Console.Write($"{row.VariantId}({row.Margin.PaymentPln}/{row.Margin.ResultPln?.ToString() ?? "?"}) ");
    Console.WriteLine($"base index={index} opening={snapshot.OpeningResultPln?.ToString() ?? "?"} state={result.State} delta={result.DeltaPln?.ToString() ?? "null"}");
    if (expectedIndex != index || snapshot.OpeningResultPln != rows[selected].Margin.ResultPln ||
        result.State != state || result.DeltaPln != amount)
        throw new Exception("Mismatch");
}

Check(0, 1, Status.Compared, 0, changed, a);
Check(1, 0, Status.Compared, 50, changed, a);
Check(0, -1, Status.VariantUnavailable, null, changed);
Check(0, 1, Status.MissingEstimate, null, changed, unknown);
Check(0, 1, Status.Compared, -25, changed, Row("A", 275));
Check(0, -1, Status.VariantUnavailable, null, a, a);
Check(0, -1, Status.VariantUnavailable, null, ("2", "A", a.Margin));
rows[0] = unknown;
Check(0, 0, Status.MissingEstimate, null, a);
Console.WriteLine("PASS");
