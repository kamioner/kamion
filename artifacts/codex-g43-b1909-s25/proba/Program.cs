using System;
using Game.Gameplay;

var rows = new[] { ("C", 10, 4), ("a", 9, 3), ("Z", 9, 2) };
Console.WriteLine("WORKING_VALUE F/K Pallets t=10 (ID, termin, szt.) " + string.Join(" ", rows));
foreach (int stock in new[]{3, 11})
{
    int left = stock, late = 0;
    Console.Write($"FIFO {stock}");
    foreach (var (id, due, qty) in rows)
    {
        int used = Math.Min(left, qty);
        left -= used;
        if (due < 10) late += qty - used;
        Console.Write($" {id}={used}");
    }
    Console.WriteLine($" zalegle={late} wolne={left}");
}

void Verify(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
var orders = Array.ConvertAll(rows, r => new CrateDeadlineLoad.Obligation(r.Item1,"F","K",r.Item2,r.Item3));
foreach (int stock in new[]{3, 11})
{
    var result = CrateDeadlineLoad.Calculate(CargoFit.Feature.Pallets,"F","K",stock,10,orders);
    Console.Write($"Termin {stock}");
    foreach (var r in result.Rows) Console.Write($" {r.Order.Id}={r.Assigned}");
    Console.WriteLine($" zalegle={result.Overdue} wolne={result.Free}");
    Verify(result.Status == CargoFit.Verdict.Compatible && result.Rows.Count == 3);
    Verify(result.Rows[0].Order.Id == "Z" && result.Rows[0].Assigned == 2);
    Verify(result.Rows[1].Order.Id == "a" && result.Rows[1].Assigned == (stock == 3 ? 1 : 3));
    Verify(result.Rows[2].Order.Id == "C" && result.Rows[2].Overdue == 0);
    Verify(result.Overdue == (stock == 3 ? 2 : 0) && result.Free == (stock == 3 ? 0 : 2));
    Verify(orders[0].Id == "C" && orders[1].OpenUnits == 3);
}
foreach (var feature in new CargoFit.Feature?[]{null, CargoFit.Feature.None, (CargoFit.Feature)8})
{
    var blocked = CrateDeadlineLoad.Calculate(feature,null,null,-1,-1,null);
    Verify(blocked.Status == (feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
    Verify(blocked.Free == null && blocked.Overdue == null && blocked.Rows.Count == 0);
    Console.WriteLine($"{feature?.ToString() ?? "null"} => {blocked.Status}");
}
