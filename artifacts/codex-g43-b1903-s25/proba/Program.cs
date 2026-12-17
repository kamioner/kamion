using static Game.Gameplay.CrateGradeGate;
using System.Linq;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var crates = new (string Id, string Type, string[] Defects)[] {
    ("e","t",Array.Empty<string>()), ("d","T",Array.Empty<string>()),
    ("c","T",new[]{"r"}), ("b","T",new[]{"x","r"}),
    ("a","T",new[]{"x","r","n"})
};
Console.WriteLine("WORKING_VALUE P/T r=Repair n=Reject");
foreach (var c in crates) Console.WriteLine($"{c.Id} {c.Type} [{string.Join(",", c.Defects)}]");
foreach (F? f in new F?[]{null,F.None,F.Pallets})
{
    var status = CargoFit.Check(F.Pallets,f).Status;
    Console.WriteLine($"{f?.ToString() ?? "null"}: {status}, grades=0");
}

var tables = new[]{("P","T",new[]{("r",Grade.Repair),("n",Grade.Reject)})};
void Verify(bool ok) { if (!ok) throw new Exception("Assertion failed"); }
foreach (var (f, expected) in new (F?,CargoFit.Verdict)[]{
    (null,CargoFit.Verdict.Unknown),(F.None,CargoFit.Verdict.Incompatible),
    (F.Pallets,CargoFit.Verdict.Compatible)})
{
    var result = Check(f,"P",crates,tables);
    Console.WriteLine($"Gate {f?.ToString() ?? "null"}: {result.Fit}, grades={result.Items.Count}");
    Verify(result.Fit == expected);
    if (f != F.Pallets) { Verify(result.Items.Count == 0); continue; }
    foreach (var item in result.Items)
        Console.WriteLine($"{item.Id} {item.Decision} {item.Reason} {string.Join(",",item.Details)}");
    Verify(result.Items.Select(i=>i.Id).SequenceEqual(new[]{"a","b","c","d","e"}));
    Verify(result.Items.Select(i=>i.Decision).SequenceEqual(new[]{
        Grade.Reject,Grade.Unknown,Grade.Repair,Grade.Accept,Grade.Unknown}));
    Verify(result.Items[3].Reason == Basis.NoDefects && result.Items[4].Reason == Basis.MissingTable);
    Verify(result.Items[0].Details.SequenceEqual(new[]{("n",Grade.Reject),("r",Grade.Repair),("x",Grade.Unknown)}));
}
Verify(crates[0].Id=="e" && crates[4].Defects[0]=="x");
Verify(Check(F.Pallets,"p",crates,tables).Items.All(i=>i.Reason==Basis.MissingTable));
Verify(Check(null,null,null,null).Fit==CargoFit.Verdict.Unknown);
Verify(Check(F.None,null,null,null).Fit==CargoFit.Verdict.Incompatible);
void Invalid(Action a) { try { a(); } catch(ArgumentException) { return; } throw new Exception("Expected error"); }
Invalid(()=>Check(F.Pallets,"P",new[]{crates[0],crates[0]},tables));
Invalid(()=>Check(F.Pallets,"P",crates,new[]{tables[0],tables[0]}));
Invalid(()=>Check(F.Pallets,"P",crates,new[]{("P","T",new[]{("r",(Grade)int.MaxValue)})}));
Invalid(()=>Check(F.Pallets,"P",new[]{("a","T",new[]{" "})},tables));
Console.WriteLine("PASS");
