using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE [0,1000) 501 gr/t, [1000,+inf) 250 gr/t");
foreach (var (kg,min,expected) in new[] {
    (0,100,0), (1,100,100), (500,0,251), (999,0,500),
    (1000,0,501), (1001,0,501), (1002,0,502), (2000,0,751) })
foreach (var declared in new Feature?[] { null, Feature.None, Feature.LooseBulk })
{
    var status = Check(Feature.LooseBulk, declared).Status;
    Console.WriteLine($"{kg} kg min={min} declared={declared?.ToString() ?? "null"} {status} gr=brak");
}
