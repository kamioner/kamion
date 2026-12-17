using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillReserveStops;
using static Game.Gameplay.ChillReserveStops.Outcome;

int count = 0;
void Verify(F? f, Leg[] legs, Outcome expected, int? stop = null, long deficit = 0,
    int capacity = 1000, int start = 600, int reserve = 200)
{
    var result = Check(f, capacity, start, reserve, legs);
    if (result != (expected, stop, deficit)) throw new Exception($"Case {count+1}: {result}");
    Console.WriteLine($"{++count} {f?.ToString() ?? "null"} {capacity}/{start}/{reserve} " +
        (legs == null ? "null" : string.Concat(Array.ConvertAll(legs, x => $"({x.ConsumptionMl},{x.RefuelMl})"))) +
        $" => {result.Status} stop={result.FirstStop?.ToString() ?? "-"} deficit={result.DeficitMl}");
}

Console.WriteLine("WORKING_VALUE ml: capacity/start/reserve (use,fill)");
const F cold = F.Refrigeration;
foreach (F? f in new F?[] { null, F.None, cold })
{
    var gate = f == null ? Unknown : Incompatible;
    Verify(f, new Leg[]{new(400,0)}, f == cold ? WithinReserveLimit : gate);
    Verify(f, new Leg[]{new(400,0),new(1,801)}, f == cold ? BelowReserve : gate,
        f == cold ? 2 : null, f == cold ? 1 : 0);
    Verify(f, new Leg[]{new(400,801)}, f == cold ? InvalidInput : gate);
}
var route = new Leg[]{new(401,801),new(999,0)};
Verify(cold | F.Pallets, route, BelowReserve, 1, 1);
if (route[0].ConsumptionMl != 401 || route[0].RefuelMl != 801) throw new Exception();
Verify(cold, new Leg[]{new(400,800),new(800,0)}, WithinReserveLimit);
Verify((F)8, null, Unknown);
Verify(cold, null, InvalidInput);
Verify(cold, Array.Empty<Leg>(), WithinReserveLimit);
Verify(cold, route, InvalidInput, start:1001);
Verify(cold, route, InvalidInput, reserve:-1);
Verify(cold, route, InvalidInput, capacity:0, start:0, reserve:0);
Verify(cold, new Leg[]{new(-1,0)}, InvalidInput);
Verify(cold, new Leg[]{new(401,0),new(0,-1)}, InvalidInput);
Verify(cold, new Leg[]{new(int.MaxValue,0)}, BelowReserve, 1, 4294967294L, int.MaxValue, 0, int.MaxValue);
Verify(cold, new Leg[]{new(0,1)}, InvalidInput, capacity:int.MaxValue, start:int.MaxValue);
Console.WriteLine($"PASS {count}");
