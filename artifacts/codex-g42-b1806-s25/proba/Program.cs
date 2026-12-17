using static Game.Gameplay.BulkLoaderQueue;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: stanowiska (ID, materiał, wolne od s) b/piasek/20 A/piasek/20");
Console.WriteLine("Zgłoszenia (ID, materiał, przyjazd s, obsługa s) c/piasek/12/3 b/piasek/10/4 X/żwir/9/2 A/piasek/10/8");
foreach (var declared in new F?[] { null, F.None, F.LooseBulk })
    Console.WriteLine($"Baza {declared?.ToString() ?? "null"} = {CargoFit.Check(F.LooseBulk, declared).Status}, brak harmonogramu");
void Check(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
{
    if (!ok) throw new Exception($"Błąd w linii {line}");
}

void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception(typeof(T).Name);
}

{
    foreach (var value in new F?[] { null, F.None, (F)128 })
    {
        var blocked = Plan(value, null, null);
        Check(blocked.Status == (value == F.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
        Check(blocked.Assignments.Count == 0 && blocked.UnsupportedIds.Count == 0);
    }
}
{
    var stations = new[] { new Station("b", 20, new[] { "piasek" }), new Station("A", 20, new[] { "piasek" }) };
    var requests = new[]
    {
        new Request("c", "piasek", 12, 3), new Request("b", "piasek", 10, 4),
        new Request("X", "żwir", 9, 2), new Request("A", "piasek", 10, 8)
    };
    var plan = Plan(F.LooseBulk, stations, requests);
    Check(plan.Status == CargoFit.Verdict.Compatible);
    Check(plan.UnsupportedIds.Count == 1 && plan.UnsupportedIds[0] == "X");
    var rows = plan.Assignments;
    Console.WriteLine($"Po {plan.Status}, pominięte: {string.Join(",", plan.UnsupportedIds)}");
    foreach (var row in rows)
        Console.WriteLine($"{row.RequestId} -> {row.StationId} [{row.StartSeconds},{row.EndSeconds}) oczekiwanie {row.WaitSeconds} s");
    Check(rows.Count == 3);
    Check(rows[0].RequestId == "A" && rows[0].StationId == "A" && rows[0].StartSeconds == 20 && rows[0].EndSeconds == 28);
    Check(rows[1].RequestId == "b" && rows[1].StationId == "b" && rows[1].StartSeconds == 20 && rows[1].EndSeconds == 24);
    Check(rows[2].RequestId == "c" && rows[2].StationId == "b" && rows[2].StartSeconds == 24 && rows[2].EndSeconds == 27);
    Check(rows[0].WaitSeconds == 10 && rows[1].WaitSeconds == 10 && rows[2].WaitSeconds == 12);
    Check(requests[0].Id == "c" && stations[0].Id == "b" && stations[0].FreeFromSeconds == 20);
}
{
    var stations = new[] { new Station("a", 0, new[] { "p" }), new Station("Z", 5, new[] { "p", "q" }) };
    var requests = new[] { new Request("a", "q", 10, 1), new Request("Z", "p", 10, 2) };
    var plan = Plan(F.LooseBulk | F.Pallets, stations, requests);
    Check(plan.Assignments[0].RequestId == "Z" && plan.Assignments[0].StationId == "Z");
    Check(plan.Assignments[1].StartSeconds == 12);
    var skipped = Plan(F.LooseBulk, Array.Empty<Station>(), requests);
    Check(skipped.UnsupportedIds.Count == 2 && skipped.UnsupportedIds[0] == "Z" && skipped.UnsupportedIds[1] == "a");
}
{
    var station = new Station("s", 0, new[] { "p" });
    var stations = new[] { station };
    var request = new Request("r", "p", long.MaxValue - 1, 1);
    Check(Plan(F.LooseBulk, stations, new[] { request }).Assignments[0].EndSeconds == long.MaxValue);
    Throws<OverflowException>(() => Plan(F.LooseBulk, stations, new[] { new Request("r", "p", long.MaxValue, 1) }));
    Throws<ArgumentNullException>(() => Plan(F.LooseBulk, stations, null));
    Throws<ArgumentException>(() => Plan(F.LooseBulk, new[] { station, station }, new[] { request }));
    Throws<ArgumentException>(() => Plan(F.LooseBulk, stations, new[] { request, request }));
    Throws<ArgumentException>(() => Plan(F.LooseBulk, stations, new[] { new Request("r", "p", 0, 0) }));
    Throws<ArgumentException>(() => Plan(F.LooseBulk, stations, new[] { new Request("r", "p", -1, 1) }));
    Throws<ArgumentException>(() => Plan(F.LooseBulk, new[] { default(Station) }, new[] { request }));
}
Console.WriteLine("PASS: deklaracje, FIFO, zajętość, brak zgodności, Ordinal, walidacja, przepełnienie");
