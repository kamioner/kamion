using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE A>B=true B>A=false | declared from to unload check wash | CargoFit");
Run(null, "A", "B", 10, 20, null);
Run(F.None, "A", "B", 10, 20, null);
Run(F.LooseBulk, "A", "B", 10, 20, null);
Run(F.LooseBulk, "B", "A", 10, 20, null);
Run(F.LooseBulk, "A", "C", 10, 20, null);
Run(F.LooseBulk, "a", "B", 10, 20, null);
Run(F.LooseBulk, "A", "B", 10, 20, 9);
Run(F.LooseBulk, "A", "B", 10, 20, 10);
Run(F.LooseBulk, "A", "B", 10, 20, 11);
Run(F.LooseBulk, "A", "B", 10, 20, 20);
Run(F.LooseBulk, "A", "B", 10, 20, 21);
Run(F.LooseBulk, "A", "B", 10, 20, -1);
Run(F.LooseBulk, "A", "B", 10, long.MaxValue, long.MaxValue-1);
Run(F.LooseBulk, "A", "B", 21, 20, null);
Run(F.LooseBulk, " ", "B", 10, 20, null);

static void Run(F? declared, string from, string to, long unload, long check, long? wash)
{
    var before = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.Write($"{declared?.ToString() ?? "null"} '{from}' '{to}' {unload} {check} {wash?.ToString() ?? "-"} | {before}");
    Console.WriteLine();
}
