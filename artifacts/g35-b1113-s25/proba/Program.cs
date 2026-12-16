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
    Console.WriteLine(" delta=N/A");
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
