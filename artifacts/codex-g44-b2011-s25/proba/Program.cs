using System;
using static Game.Gameplay.ReceiptNoticeWindow;
using static Game.Gameplay.CargoFit;

var failed = new Attempt("F", 86399, false);
var edge = new Attempt("A", 86410, true);
var late = new Attempt("B", 86411, true);
var history = new[] { late, failed, edge };
void Check(Feature? declared, long now, Attempt[] attempts, State expected, long? left, string id)
{
    var baseline = Game.Gameplay.CargoFit.Check(Feature.Pallets, declared).Status;
    var result = Evaluate(declared, 86390, 20, now, attempts);
    Console.WriteLine($"{declared?.ToString() ?? "null"} t={now} [{string.Join(",", Array.ConvertAll(attempts, x => x.Id))}] {baseline} -> {result.Status} deadline={result.DeadlineSeconds} remaining={result.RemainingSeconds} first={result.FirstSuccess?.Id}");
    if (result.Status != expected || result.RemainingSeconds != left || result.FirstSuccess?.Id != id ||
        result.DeadlineSeconds != (declared == Feature.Pallets ? 86410L : (long?)null))
        throw new Exception("Unexpected result");
}
Console.WriteLine("WORKING_VALUE receipt=86390 limit=20 F=86399 failed A=86410 B=86411 a=86410 successful");
foreach (long t in new long[] { 86400, 86410, 86412 })
{
    Check(null, t, history, State.Unknown, null, null);
    Check(Feature.None, t, history, State.Incompatible, null, null);
    Check(Feature.Pallets, t, history, t == 86400 ? State.Open : State.OnTime,
        t == 86400 ? 10 : (long?)null, t == 86400 ? null : "A");
}
Check(Feature.Pallets, 86410, new[] { failed }, State.Open, 0, null);
Check(Feature.Pallets, 86412, new[] { failed }, State.Overdue, -2, null);
Check(Feature.Pallets, 86412, new[] { failed, late }, State.Late, null, "B");
Check(Feature.Pallets, 86412, new[] { new Attempt("a", 86410, true), edge }, State.OnTime, null, "A");
if (history[0].Id != "B" || history[1].Id != "F" || history[2].Id != "A") throw new Exception();
void Reject<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
Reject<OverflowException>(() => Evaluate(Feature.Pallets, long.MaxValue, 1, long.MaxValue, history));
Reject<ArgumentException>(() => Evaluate(Feature.Pallets, 0, 0, 0, new[] { edge, edge }));
Reject<ArgumentException>(() => Evaluate(Feature.Pallets, 86400, 0, 86400, history));
Reject<ArgumentNullException>(() => Evaluate(Feature.Pallets, 0, 0, 0, null));
Reject<ArgumentOutOfRangeException>(() => Evaluate(Feature.Pallets, 0, -1, 0, history));
Reject<ArgumentOutOfRangeException>(() => Evaluate(Feature.Pallets, 1, 0, 0, history));
Console.WriteLine("PASS including validation, overflow and input order");
