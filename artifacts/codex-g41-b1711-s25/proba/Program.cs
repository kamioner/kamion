using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE trip=[10,40) threshold=5 s");
foreach (var (gen, shore) in new[] {
    (new[]{(10,25)}, new[]{(25,40)}),
    (new[]{(28,40),(10,15)}, new[]{(19,24)}),
    (Array.Empty<(int,int)>(), Array.Empty<(int,int)>())
})
foreach (F? declared in new F?[]{null,F.None,F.Refrigeration})
{
    var status = CargoFit.Check(F.Refrigeration, declared).Status;
    Console.Write($"G={string.Join(",",gen)} S={string.Join(",",shore)} declared={declared?.ToString() ?? "null"} {status}");
    Console.WriteLine(" gaps=n/a threshold=n/a");
}
