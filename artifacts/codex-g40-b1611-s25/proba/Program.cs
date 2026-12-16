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
