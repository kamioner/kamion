using static Game.Gameplay.PalletExitBlockers;
using System.Linq;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var layout = new (string id, int x, int y, int w, int d)[] {
    ("cel", 50, 80, 50, 20), ("za", 50, 100, 50, 20),
    ("blisko", 99, 60, 30, 20), ("bok", 0, 0, 50, 20), ("drzwi", 50, 0, 20, 20)
};
Console.WriteLine("WORKING_VALUE 150x120 mm, cel, (ID,x,y,w,d) " + string.Join(" ", layout));
foreach (var declared in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} -> {fit.Status}, missing=[{string.Join(",", fit.Missing)}]");
}

var pallets = Array.ConvertAll(layout, p => new PalletExitBlockers.Pallet(p.id,p.x,p.y,p.w,p.d));
void Verify(F? f, PalletExitBlockers.Status expected, string ids)
{
    var result = PalletExitBlockers.Check(f, 150, 120, pallets, "cel");
    Console.WriteLine($"{f?.ToString() ?? "null"} -> {result.State}, ID=[{string.Join(",",result.Ids)}]");
    if (result.State != expected || string.Join(",",result.Ids) != ids) throw new Exception();
}
Verify(null, PalletExitBlockers.Status.Unknown, "");
Verify(F.None, PalletExitBlockers.Status.Incompatible, "");
Verify(F.Pallets, PalletExitBlockers.Status.Compatible, "drzwi,blisko");

void Require(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
Require(pallets.Select(p => p.Id).SequenceEqual(layout.Select(p => p.id)), "order unchanged");
var clear = Check(F.Pallets,150,120,pallets,"drzwi");
Require(clear.State == Status.Compatible && clear.Ids.Count == 0, "clear");
Require(Check(null,0,0,null,null).State == Status.Unknown &&
    Check((F)8,0,0,null,null).State == Status.Unknown &&
    Check(F.None,0,0,null,null).State == Status.Incompatible &&
    Check(F.Pallets,150,120,null,"cel").State == Status.InvalidInput, "gate");
var target = pallets[0];
var tie = new[] { target, new Pallet("a",75,0,25,20), new Pallet("z",50,0,25,20) };
Require(Check(F.Pallets | F.Refrigeration,150,120,tie,"cel").Ids.SequenceEqual(new[]{"z","a"}), "tie");
foreach (var bad in new[] {
    new Pallet("cel",0,0,1,1), new Pallet(" ",0,0,1,1), new Pallet("x",50,79,1,2),
    new Pallet("x",-1,0,1,1), new Pallet("x",0,0,0,1), new Pallet("x",0,0,1,-1),
    new Pallet("x",int.MaxValue,0,1,1), new Pallet("x",0,int.MaxValue,1,1) })
    Require(Check(F.Pallets,int.MaxValue,int.MaxValue,new[]{target,bad},"cel").State == Status.InvalidInput,
        $"invalid ({bad.Id},{bad.X},{bad.Y},{bad.Width},{bad.Depth})");
Require(Check(F.Pallets,150,120,new[]{target},"x").State == Status.InvalidInput &&
    Check(F.Pallets,99,120,new[]{target},"cel").State == Status.InvalidInput, "missing or outside");
