using System.Linq;
using Gate = Game.Gameplay.ReceiptHandoverGate;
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
    var plan = c.plan.Split(',', StringSplitOptions.RemoveEmptyEntries);
    var rows = c.rows.Split(',').Select(row =>
    {
        var fields = row.Split('/');
        return new Gate.Entry(fields[0], Enum.Parse<Gate.Outcome>(fields[1]), fields[2]);
    }).ToArray();
    var result = Gate.Check(c.declared, plan, rows);
    if (string.Join(",", plan) != c.plan || rows[0].Id != c.rows.Split('/')[0])
        throw new Exception("Input changed");
    Array.Reverse(rows);
    if (!result.Blockers.SequenceEqual(Gate.Check(c.declared, plan, rows).Blockers))
        throw new Exception("Order");
    var actual = string.Join(",", result.Blockers.Select(b => $"{b.Id}:{b.Code}"));
    Console.WriteLine($"  {result.Fit} CanSign={result.CanSign} [{actual}]");
    if (result.Fit != c.expected || actual != c.blockers ||
        result.CanSign != (c.expected == Verdict.Compatible && c.blockers == ""))
        throw new Exception($"Expected {c.expected} [{c.blockers}]");
}
var malformed = Gate.Check(Feature.Pallets, new[] { " ", "A" }, new[] { default(Gate.Entry) });
var absent = Gate.Check(Feature.Pallets, null, null);
if (malformed.CanSign || absent.CanSign ||
    !malformed.Blockers.Select(b => b.Code).SequenceEqual(new[] { Gate.Issue.InvalidResultId,
        Gate.Issue.InvalidOutcome, Gate.Issue.InvalidPlanId, Gate.Issue.NoResult }) ||
    !absent.Blockers.Select(b => b.Code).SequenceEqual(new[] { Gate.Issue.EmptyPlan, Gate.Issue.MissingResults }))
    throw new Exception("Invalid input");
Console.WriteLine("PASS: malformed IDs, default entry and null lists");
