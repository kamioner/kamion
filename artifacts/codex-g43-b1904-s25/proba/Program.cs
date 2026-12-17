using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE declared base first step height cap | CargoFit");
foreach (var (d,b,f,s,h,c) in new (F?,int,int,int,int,int)[] {
    (null,100,200,50,400,9), (F.None,100,200,50,400,9),
    (F.Pallets,100,200,50,400,9), (F.Pallets,100,200,50,400,2),
    (F.Pallets,100,200,50,100,9), (F.Pallets,100,200,50,99,9),
    (F.Pallets,100,200,50,299,9), (F.Pallets,100,200,50,300,9),
    (F.Pallets,100,200,50,400,0)
})
{
    var status = CargoFit.Check(F.Pallets,d).Status;
    Console.WriteLine($"{d?.ToString() ?? "null"} {b} {f} {s} {h} {c} | {status}");
}
