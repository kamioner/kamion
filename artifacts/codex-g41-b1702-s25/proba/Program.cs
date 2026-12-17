using System;
using System.Linq;
using S = Game.Gameplay.ChillSetpointGrid.Status;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE | declared band current grid | CargoFit | outcome setpoint delta");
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
    var snapshot = grid?.ToArray();
    var result = ChillSetpointGrid.Choose(declared,min,max,current,grid);
    int? expected = fit != CargoFit.Verdict.Compatible || grid == null || min > max
        ? null
        : grid.Where(x => min <= x && x <= max)
              .OrderBy(x => Math.Abs((decimal)x-current)).ThenBy(x => x)
              .Select(x => (int?)x).FirstOrDefault();
    S status = fit == CargoFit.Verdict.Unknown ? S.Unknown :
               fit == CargoFit.Verdict.Incompatible ? S.Incompatible :
               grid == null || min > max ? S.InvalidInput :
               expected.HasValue ? S.Selected : S.NoOption;
    if (result != (status,expected,(long?)expected-current) ||
        (grid != null && !snapshot.SequenceEqual(grid)))
        throw new Exception($"Unexpected {result} for {options}");
    Console.WriteLine($" | {result} PASS");
}
