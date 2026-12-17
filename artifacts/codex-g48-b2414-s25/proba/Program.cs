using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.RailStorage.Status;

// WORKING_VALUE: fictional scenario and boundary probes.
Check(Pallets, 100, 130, 30, 15, 125, Quoted, 0, 0);
Check(Pallets, 100, 131, 30, 15, 125, Quoted, 1, 125);
Check(Pallets, 100, 145, 30, 15, 125, Quoted, 1, 125);
Check(Pallets, 100, 146, 30, 15, 125, Quoted, 2, 250);
Check(Pallets, 100, 100, 30, 15, 125, Quoted, 0, 0);
Check(null, 100, 146, 30, 15, 125, Unknown, null, null);
Check(None, 100, 146, 30, 15, 125, Incompatible, null, null);
Check(Pallets, 100, null, 30, 15, 125, NoSolution, null, null);
Check(Pallets, 100, 99, 30, 15, 125, InvalidInput, null, null);
Check(Pallets, 0, 1, 0, 0, 125, InvalidInput, null, null);
Check(Pallets, 0, 1, 0, 1, -1, InvalidInput, null, null);
Check(Pallets, 0, 2, 0, 1, long.MaxValue, Overflow, null, null);
Check(Pallets, 0, long.MaxValue, 0, 1, 1, Quoted, long.MaxValue, long.MaxValue);
Check(Pallets, 1, long.MaxValue, long.MaxValue, 2, 125, Quoted, 0, 0);

static void Check(CargoFit.Feature? declared, long ready, long? pickup,
            long free, long duration, long rate, RailStorage.Status expected, long? units, long? cost)
{
    var fit = CargoFit.Check(Pallets, declared).Status;
    var result = RailStorage.Quote(declared, ready, pickup, free, duration, rate);
    var baseline = expected == Unknown ? CargoFit.Verdict.Unknown :
        expected == Incompatible ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Compatible;
    if (fit != baseline || result.Outcome != expected || result.Units != units || result.TotalGrosze != cost)
        throw new Exception($"Failed: {fit} {result.Outcome} {result.Units} {result.TotalGrosze}");
    Console.WriteLine($"PASS {declared?.ToString() ?? "null"} {ready} {pickup} {free} {duration} {rate} | {fit} -> {result.Outcome} {units} {cost}");
}
