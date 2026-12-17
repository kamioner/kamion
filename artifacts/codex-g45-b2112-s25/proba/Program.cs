#nullable disable
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
// WORKING_VALUE
string[] Ids(string s) => s.Select(c => c.ToString()).ToArray();
int count = 0;
void Check(bool ok) { if (!ok) throw new Exception("FAIL " + count); count++; }
void Case(string lane, string request, string prefix, string aside, string missing,
    F? declared = F.Pallets, V status = V.Compatible)
{
    var units = Ids(lane);
    var wanted = Ids(request);
    var before = CargoFit.Check(F.Pallets, declared).Status;
    var r = DockTransferLane.Plan(units, wanted, declared);
    Check(before == status && r.Status == status);
    Check(r.Prefix.SequenceEqual(Ids(prefix)));
    Check(r.SetAside.SequenceEqual(Ids(aside)));
    Check(r.Missing.SequenceEqual(Ids(missing)));
    Check(units.SequenceEqual(Ids(lane)) && wanted.SequenceEqual(Ids(request)));
    Console.WriteLine($"{lane}|{request}|{declared?.ToString() ?? "null"}|{before}|{r.Status}|{prefix}|{aside}|{missing}");
}
Console.WriteLine("WORKING_VALUE lane|request|declared|CargoFit|status|prefix|aside|missing");
Case("ABCD", "AD", "ABCD", "BC", "");
Case("ABCD", "A", "A", "", "");
Case("ABCD", "D", "ABCD", "ABC", "");
Case("ABCD", "ZY", "", "", "YZ");
Case("ABCD", "", "", "", "");
Case("", "A", "", "", "A");
Case("aABC", "ZBBAx", "aAB", "a", "Zx");

Case("AB","BZ","","","",null,V.Unknown);
Case("AB","BZ","","","",F.None,V.Incompatible);
Case("AB","BZ","","","",(F)8,V.Unknown);
void Invalid(string[] lane,string[] request,Type expected)
{
    try { DockTransferLane.Plan(lane,request,F.Pallets); }
    catch (ArgumentException e) { Check(e.GetType()==expected); Console.WriteLine(e.GetType().Name+" "+e.ParamName); return; }
    throw new Exception("Accepted invalid input");
}
Invalid(null,Ids("A"),typeof(ArgumentNullException));
Invalid(Ids("A"),null,typeof(ArgumentNullException));
Invalid(Ids("ABB"),Ids("A"),typeof(ArgumentException));
Invalid(Ids(" "),Ids("A"),typeof(ArgumentException));
Invalid(Ids("A"),new string[]{null},typeof(ArgumentException));
Console.WriteLine($"PASS {count}");
