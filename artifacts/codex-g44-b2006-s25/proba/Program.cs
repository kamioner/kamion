using System;
using System.Linq;
using static Game.Gameplay.ReceiptDefectUnion;
using static Game.Gameplay.CargoFit;

class Program
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Assertion failed");
    }

    static void Main()
    {
        var rows = new[] { ("A", "mokry"), ("A", "zgnieciony"), ("A", "mokry") };
        var original = rows.ToArray();
        Console.WriteLine("WORKING_VALUE " + string.Join(", ", rows));
        var raw = rows.GroupBy(r => r.Item2).ToDictionary(g => g.Key, g => g.Count());
        Check(rows.Length == 3 && raw["mokry"] == 2 && raw["zgnieciony"] == 1);
        Console.WriteLine($"Przed: {rows.Length} wpisy, mokry {raw["mokry"]}, zgnieciony {raw["zgnieciony"]}");
        foreach (var pair in new[] { ((Feature?)null, Verdict.Unknown), (Feature.None, Verdict.Incompatible),
                                     ((Feature)9, Verdict.Unknown) })
        {
            var blocked = Calculate(pair.Item1, rows);
            Check(blocked.Status == pair.Item2 && blocked.Data == null && Calculate(pair.Item1, null).Data == null);
            Console.WriteLine($"{pair.Item1?.ToString() ?? "null"}: {blocked.Status}, brak podsumowania");
        }
        var (status, data) = Calculate(Feature.Pallets, rows);
        Check(status == Verdict.Compatible && data.AffectedCount == 1 && rows.SequenceEqual(original));
        Check(data.CausesByCarton["A"].SequenceEqual(new[] { "mokry", "zgnieciony" }));
        Check(data.CountsByCause.Count == 2 && data.CountsByCause["mokry"] == 1 && data.CountsByCause["zgnieciony"] == 1);
        Console.WriteLine($"Pallets: {status}, kartony {data.AffectedCount}, mokry {data.CountsByCause["mokry"]}, zgnieciony {data.CountsByCause["zgnieciony"]}");
        var sorted = Calculate(Feature.Pallets, new[] { ("a","x"), ("A","x"), ("a","X") }).Data;
        Check(sorted.CausesByCarton.Keys.SequenceEqual(new[] { "A","a" }) &&
              sorted.CausesByCarton["a"].SequenceEqual(new[] { "X","x" }) &&
              sorted.CountsByCause.Keys.SequenceEqual(new[] { "X","x" }) &&
              sorted.CountsByCause["x"] == 2 && sorted.CountsByCause["X"] == 1);
        Check(Calculate(Feature.Pallets, Array.Empty<(string,string)>()).Data.AffectedCount == 0);
        try { Calculate(Feature.Pallets, null); throw new Exception(); } catch (ArgumentNullException) {}
        foreach (var bad in new (string,string)[] { (null,"x"), (" ","x"), ("A",""), ("A",null) })
            try { Calculate(Feature.Pallets, new[] { bad }); throw new Exception(); } catch (ArgumentException) {}
        Console.WriteLine("PASS");
    }
}
