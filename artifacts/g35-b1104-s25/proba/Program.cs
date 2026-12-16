using System;
using System.Collections.Generic;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE: plan 10 km, 20 l/100 km, 5 PLN/l");
var trips = new Dictionary<Guid, ApproachVariance>();
void Add(Guid id, double? km, decimal? expected)
{
    var variance = ApproachVariance.Calculate(10, km, 20, 5m);
    trips.Add(id, variance);
    Console.WriteLine($"{id}: {km?.ToString() ?? "brak"} km, delta {variance.DifferencePln?.ToString() ?? "brak"} PLN");
    if (variance.DifferencePln != expected) throw new Exception(id.ToString());
}
var a = new Guid(1, 0, 0, new byte[8]);
var b = new Guid(2, 0, 0, new byte[8]);
var c = new Guid(3, 0, 0, new byte[8]);
Add(a, 14, 4m);
Add(b, 6, -4m);
Add(c, null, null);
