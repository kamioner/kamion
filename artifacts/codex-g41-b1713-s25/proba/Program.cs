using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillLotHistory;

class Program
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Assertion failed");
    }

    static void Reject(Action call)
    {
        try { call(); }
        catch (ArgumentException) { return; }
        throw new Exception("Expected ArgumentException");
    }

    static void Main()
    {
        Console.WriteLine("WORKING_VALUE [s] C/Y [11,14), B/X [15,25), A/X [0,10), B/X [8,12); alarm X [10,20)");
        {
            var unknown = Calculate(null, null, null);
            var missing = Calculate(F.None, null, null);
            Check(unknown.Status == CargoFit.Verdict.Unknown && unknown.Exposure.Count == 0);
            Check(missing.Status == CargoFit.Verdict.Incompatible && missing.Exposure.Count == 0);
            Console.WriteLine("PASS Declaration");
        }
        {
            var stays = new[] { ("C","Y",11L,14L), ("B","X",15L,25L), ("A","X",0L,10L), ("B","X",8L,12L) };
            var alarms = new[] { ("X",10L,20L) };
            var result = Calculate(F.Refrigeration, stays, alarms);
            Check(result.Status == CargoFit.Verdict.Compatible);
            Check(result.Exposure.SequenceEqual(new[] { ("A",0L), ("B",7L), ("C",0L) }));
            Check(stays[0].Item1 == "C" && stays[1].Item3 == 15L);
            foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
            {
                var r = Calculate(f, stays, alarms);
                Console.WriteLine($"{f?.ToString() ?? "null"} {r.Status} [{string.Join(", ", r.Exposure)}]");
            }
            Console.WriteLine("PASS UnloadingOtherChamberAndPartialCoverage");
        }
        {
            var alarms = new[] { ("X",5L,long.MaxValue), ("Y",0L,5L), ("X",0L,5L) };
            var stays = new[] { ("A","X",0L,8L), ("A","X",8L,long.MaxValue), ("B","Y",5L,6L) };
            var result = Calculate(F.Refrigeration | F.Pallets, stays, alarms);
            Check(result.Exposure.SequenceEqual(new[] { ("A",long.MaxValue), ("B",0L) }));
            Check(alarms[0].Item2 == 5L);
            Console.WriteLine("PASS AdjacentPeriodsAndMaximumTime");
        }
        {
            var stays = new[] { ("A","X",0L,2L) };
            var alarms = new[] { ("X",0L,2L) };
            Reject(() => Calculate(F.Refrigeration, null, alarms));
            Reject(() => Calculate(F.Refrigeration, stays, null));
            Reject(() => Calculate(F.Refrigeration, stays, new[] { ("X",0L,2L), ("X",1L,3L) }));
            Reject(() => Calculate(F.Refrigeration, new[] { ("A","X",0L,2L), ("A","Y",1L,3L) }, alarms));
            Reject(() => Calculate(F.Refrigeration, new[] { (" ","X",0L,1L) }, alarms));
            Reject(() => Calculate(F.Refrigeration, stays, new[] { ("",0L,1L) }));
            Reject(() => Calculate(F.Refrigeration, stays, new[] { ("X",-1L,1L) }));
            Reject(() => Calculate(F.Refrigeration, stays, new[] { ("X",2L,2L) }));
            Reject(() => Calculate(F.Refrigeration, stays, new[] { ("X",3L,2L) }));
            Console.WriteLine("PASS InvalidHistory");
        }
    }
}
