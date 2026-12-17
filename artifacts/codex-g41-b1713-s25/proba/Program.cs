using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

class Program
{
    static void Main()
    {
        Console.WriteLine("WORKING_VALUE [s] C/Y [11,14), B/X [15,25), A/X [0,10), B/X [8,12); alarm X [10,20)");
        foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
            Console.WriteLine($"{f?.ToString() ?? "null"} {CargoFit.Check(F.Refrigeration, f).Status} ekspozycja: brak funkcji");
    }
}
