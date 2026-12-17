using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE A=(20,5kg) B=(60,5kg) lots=(5kg,[20,60]),(5kg,[20,20])");
foreach (F? declared in new F?[] { null, F.None, F.Refrigeration })
    Console.WriteLine($"{declared?.ToString() ?? "null"} => {CargoFit.Check(F.Refrigeration, declared).Status}");
