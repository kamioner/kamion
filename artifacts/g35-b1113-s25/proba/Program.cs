using System;
using Game.Gameplay;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

// WORKING_VALUE
var profile = Guid.NewGuid();
CompanyPeriodResult Result(int first, int last, decimal opening, decimal amount)
{
    var entry = new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(first), amount);
    var days = CompanyDaySeries.Project(first, opening, new[] { entry }, TimeSpan.FromDays(last + 1));
    if (!CompanyPeriodResult.TryCalculate(days, first, last, out var result)) throw new Exception();
    return result;
}

void Check(int a, int b, int c, int d, decimal x, decimal y, decimal? expected, bool same = true)
{
    var left = Result(Math.Min(a,b), Math.Max(a,b), 100m, x);
    var right = Result(Math.Min(c,d), Math.Max(c,d), 200m, y);
    Console.Write($"[{a},{b}] [{c},{d}] same={same} opening=100/200 results={left.CalculatedResultPln}/{right.CalculatedResultPln}");
    var valid = PeriodResultDelta.TryCalculate((profile, a, b, left),
        (same ? profile : Guid.NewGuid(), c, d, right), out var delta);
    if (valid != expected.HasValue || delta != expected.GetValueOrDefault()) throw new Exception("delta");
    Console.WriteLine(valid ? $" delta={delta}" : " rejected");
}

Check(0,1,2,3,3,3,0);
Check(0,0,1,1,-2,3,5);
Check(0,1,1,2,-2,3,null);
Check(0,1,4,5,3,-2,-5);
Check(1,0,2,3,3,3,null);
Check(0,1,3,2,3,3,null);
Check(0,1,2,4,3,3,null);
Check(2,3,0,1,3,3,null);
Check(0,1,2,3,3,3,null,false);

var single = Result(0,0,0,1);
var min = Result(0,0,0,decimal.MinValue);
if (PeriodResultDelta.TryCalculate((profile,0,0,null),(profile,1,1,single),out _) ||
    PeriodResultDelta.TryCalculate((Guid.Empty,0,0,single),(Guid.Empty,1,1,single),out _) ||
    PeriodResultDelta.TryCalculate((profile,-1,-1,single),(profile,0,0,single),out _) ||
    PeriodResultDelta.TryCalculate((profile,0,0,min),(profile,1,1,single),out _))
    throw new Exception("invalid context or overflow");
Console.WriteLine("PASS null, empty profile, negative day, overflow");
