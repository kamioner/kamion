using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: stanowiska (ID, materiał, wolne od s) b/piasek/20 A/piasek/20");
Console.WriteLine("Zgłoszenia (ID, materiał, przyjazd s, obsługa s) c/piasek/12/3 b/piasek/10/4 X/żwir/9/2 A/piasek/10/8");
foreach (var declared in new F?[] { null, F.None, F.LooseBulk })
    Console.WriteLine($"Baza {declared?.ToString() ?? "null"} = {CargoFit.Check(F.LooseBulk, declared).Status}, brak harmonogramu");
