using System;
using static Game.Gameplay.CargoFit;

// WORKING_VALUE. Each row is ID/outcome/reason.
var cases = new (Feature? declared, Verdict expected, string plan, string rows, string blockers)[]
{
    (null, Verdict.Unknown, "", "X/Missing/", ""),
    (Feature.None, Verdict.Incompatible, "", "X/Missing/", ""),
    (Feature.Pallets, Verdict.Compatible, "A,B", "A/Accepted/,A/Refused/damage", "A:MultipleResults,B:NoResult"),
    (Feature.Pallets, Verdict.Compatible, "A,B", "B/Missing/ ,A/Refused/", "A:MissingReason,B:MissingReason"),
    (Feature.Pallets, Verdict.Compatible, "A,B,C", "C/Missing/lost,B/Refused/damage,A/Accepted/", ""),
    (Feature.Pallets, Verdict.Compatible, "", "X/Missing/", ":EmptyPlan,X:UnexpectedId,X:MissingReason"),
    (Feature.Pallets, Verdict.Compatible, "a,A,A", "A/Accepted/,A/Accepted/,a/99/,x/Accepted/", "A:DuplicatePlanId,A:MultipleResults,a:InvalidOutcome,a:NoResult,x:UnexpectedId")
};
foreach (var c in cases)
{
    var fit = Check(Feature.Pallets, c.declared);
    if (fit.Status != c.expected) throw new Exception("CargoFit");
    Console.WriteLine($"{c.declared?.ToString() ?? "null"} [{c.plan}] [{c.rows}] => {fit.Status}");
}
