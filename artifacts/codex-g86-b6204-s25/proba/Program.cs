using System;
using System.Linq;
using static Game.Gameplay.GelatoPrecool;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.GelatoPrecool.Outcome;

// WORKING_VALUE
const Feature both = Feature.Pallets | Feature.Refrigeration;
int assertions = 0;
void Expect(bool ok)
{
    if (!ok) throw new Exception($"FAIL #{assertions+1}");
    assertions++;
}
void Verify(Outcome status, long? minute, Measurement[] data, long duration = 5,
    int min = -200, int max = -180, Feature? features = both, Verdict fit = Verdict.Compatible)
{
    var copy = data?.ToArray();
    var r = Evaluate(features, min, max, duration, data);
    Expect(r.Fit == fit);
    Expect(r.Status == status);
    Expect(r.ReadyMinute == minute);
    if (data != null) Expect(data.SequenceEqual(copy));
    Console.WriteLine($"{assertions}: {r.Fit} {r.Status} {r.ReadyMinute}".TrimEnd());
}
Measurement M(string id, long from, long to, int temp = -190) => new(id, from, to, temp);
var history = new[]{M("z",1438,1440,-200), M("Z",1440,1448,-180), M("a",1450,1460)};
Verify(Ready,1443,history);
Verify(Ready,1443,history);
Verify(Infeasible,null,[M("a",0,4),M("b",5,9)]);
Verify(Ready,10,[M("a",0,4),M("b",5,10)]);
foreach (int t in new[]{-201,-179}) Verify(Ready,10,[M("a",0,4),M("b",4,5,t),M("c",5,11)]);
Verify(Ready,5,[M("a",0,5,-180)],min:-180);
Verify(Infeasible,null,[]);
Verify(Ready,long.MaxValue,[M("a",long.MaxValue-5,long.MaxValue)]);
Verify(Infeasible,null,[M("a",long.MaxValue-4,long.MaxValue)]);
foreach (Feature? f in new Feature?[]{null,(Feature)8,Feature.Pallets,Feature.Refrigeration})
    Verify(Skipped,null,null,0,1,0,f,f == null || f == (Feature)8 ? Verdict.Unknown : Verdict.Incompatible);
foreach (var tail in new[]{M(null,5,6),M(" ",5,6),M("a",5,6),M("b",4,6),M("b",0,1),M("b",5,5),M("b",7,6)})
    Verify(InvalidData,null,[M("a",0,5),tail]);
Verify(InvalidData,null,null);
Verify(InvalidData,null,[M("a",-1,5)]);
Verify(InvalidData,null,history,5,-180,-200);
Verify(InvalidData,null,history,0);
Verify(InvalidData,null,history,-1);
Console.WriteLine($"PASS assertions={assertions}");
