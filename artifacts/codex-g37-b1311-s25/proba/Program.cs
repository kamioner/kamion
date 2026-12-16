using Game.Gameplay;
using D = Game.Gameplay.DeliveryLedger.Delivery;

Console.WriteLine("WORKING_VALUE | PLN | DefinitionId=A | null=open");
Check(("A",30), ("B",70));
Check();
Check(("A",null));
Check(("A",0));
Check(("A",null), ("A",0.15m), ("a",2), ("A",0.85m));
Check(("B",70));

void Check(params (string Route, decimal? Amount)[] input)
{
    var rows = input.Select(x => new D(Guid.NewGuid(), x.Route, x.Amount)).ToArray();
    var before = rows.ToArray();
    var paid = rows.Where(x => x.Payment.HasValue);
    decimal total = paid.Sum(x => x.Payment.Value);
    decimal route = paid.Where(x => x.DefinitionId == "A").Sum(x => x.Payment.Value);
    decimal? share = total == 0 ? null : route / total;
    string data = string.Join(", ", input.Select(x => $"{x.Route}={x.Amount?.ToString() ?? "null"}"));
    Console.WriteLine($"[{data}] LINQ: {route}/{total} => {share?.ToString() ?? "undefined"}");
    var result = PayoutConcentration.Calculate(rows, "A");
    if (result.RoutePayout != route || result.CompanyPayout != total || result.Share != share ||
        !rows.SequenceEqual(before))
        throw new Exception($"Mismatch or input change: {data}");
    Console.WriteLine($"PASS: {result.RoutePayout}/{result.CompanyPayout} => {result.Share?.ToString() ?? "undefined"}, unchanged");
}
