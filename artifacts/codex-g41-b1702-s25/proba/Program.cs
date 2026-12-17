using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE | declared band current grid | CargoFit");
const F cold = F.Refrigeration;
foreach (F? f in new F?[]{null,F.None,cold})
    Check(f,-20,-10,-15,new[]{-10,-20,-20,0});
Check(cold,-20,-10,-11,new[]{-20,-10});
Check(cold,-20,-10,-15,new[]{-21,-9});
Check(cold,0,0,0,new[]{0});
Check(cold,0,1,1,Array.Empty<int>());
Check(cold,1,0,0,new[]{0});
Check(cold,0,1,0,null);
Check(null,1,0,0,null);
Check(F.None,1,0,0,null);
Check((F)10,0,0,0,new[]{0});
Check(cold|F.Pallets,int.MinValue,int.MaxValue,int.MinValue,new[]{int.MaxValue});
Check(cold,int.MinValue,int.MaxValue,int.MaxValue,new[]{int.MinValue});

void Check(F? declared,int min,int max,int current,int[] grid)
{
    var fit = CargoFit.Check(cold,declared).Status;
    string options = grid == null ? "null" : "["+string.Join(",",grid)+"]";
    Console.Write($"{declared?.ToString() ?? "null"} [{min},{max}] {current} {options} | {fit}");
    Console.WriteLine();
}
