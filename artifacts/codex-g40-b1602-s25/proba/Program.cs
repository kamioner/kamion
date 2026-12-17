using static Game.Gameplay.PalletDoorPassage;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

Console.WriteLine("WORKING_VALUE mm: drzwi 850x2100, luzy L/P/D/G 20/30/40/60");
Console.WriteLine("A 1200x800x2000, B 1200x800x2001, obrot dozwolony");
foreach (var (declared, expected) in new (F?, V)[] {
    (null, V.Unknown), (F.None, V.Incompatible), (F.Pallets, V.Compatible) })
{
    var status = CargoFit.Check(F.Pallets, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"}: CargoFit={status}");
    if (status != expected) throw new Exception("CargoFit");

    var pieces = new[] { new Piece("A",1200,800,2000,true), new Piece("B",1200,800,2001,true),
        new Piece("C",1200,800,2000,false), new Piece("D",800,800,2000,true),
        new Piece("E",1200,801,2000,true) };
    var report = Check(declared, pieces,850,2100,20,30,40,60);
    if (report.Status != expected) throw new Exception("Status");
    if (expected != V.Compatible)
    {
        if (report.Pieces.Count != 0 || Check(declared,null,0,0,0,0,0,0).Status != expected)
            throw new Exception("Gate");
        continue;
    }
    var outcomes = new[] { Passage.Rotated90, Passage.TooTall, Passage.RotationForbidden,
        Passage.Straight, Passage.TooWide };
    if (report.Pieces.Count != outcomes.Length) throw new Exception("Count");
    for (int i=0;i<outcomes.Length;i++)
    {
        Console.WriteLine(report.Pieces[i]);
        if (report.Pieces[i] != (((char)('A'+i)).ToString(), outcomes[i])) throw new Exception("Piece");
    }
}
static void Invalid(Action action)
{
    try { action(); } catch (ArgumentException) { return; }
    throw new Exception("Expected invalid input");
}
var max = new Piece("MAX",int.MaxValue,1,int.MaxValue,false);
if (Check(F.Pallets,new[]{max},int.MaxValue,int.MaxValue,0,0,0,0).Pieces[0].Result != Passage.Straight)
    throw new Exception("Boundary");
Invalid(()=>Check(F.Pallets,null,1,1,0,0,0,0));
Invalid(()=>Check(F.Pallets,new[]{max,max},1,1,0,0,0,0));
Invalid(()=>Check(F.Pallets,new[]{default(Piece)},1,1,0,0,0,0));
Invalid(()=>Check(F.Pallets,new[]{new Piece("X",1,0,1,false)},1,1,0,0,0,0));
Invalid(()=>Check(F.Pallets,new[]{max},1,1,-1,0,0,0));
Invalid(()=>Check(F.Pallets,new[]{max},1,1,int.MaxValue,int.MaxValue,0,0));
Invalid(()=>Check(F.Pallets,new[]{max},1,1,0,0,0,1));
Console.WriteLine("PASS");
