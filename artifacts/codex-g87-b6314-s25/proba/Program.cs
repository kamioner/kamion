using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.FoldCrateAging;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

// WORKING_VALUE
int count = 0;
void Check(bool ok) {
    if (!ok) throw new Exception($"Failed assertion {count+1}");
    count++;
}
void Invalid<T>(Action action) where T : Exception {
    try { action(); } catch(Exception e) { Check(e.GetType()==typeof(T)); return; }
    throw new Exception("Expected " + typeof(T));
}
var loans = new[] {
    new Loan("b","Z",1,8,15), new Loan("A","Z",0,4), new Loan("c","a",10,12),
    new Loan("d","Z",2,20), new Loan("e","X",11,12), new Loan("f","X",2,5,10)
};
for(int i=0;i<3;i++) {
    if(i==2) Array.Reverse(loans);
    var copy=loans.ToArray();
    var r=At(F.Pallets|F.Refrigeration,10,loans);
    Check(r.Status==V.Compatible);
    Check(loans.SequenceEqual(copy));
    Check(r.Customers.Select(x=>x.CustomerId).SequenceEqual(new[]{"Z","a"}));
    Check(r.Customers[0].Open.Select(x=>x.CrateId).SequenceEqual(new[]{"A","b","d"}));
    Check(r.Customers[1].Open.Single().CrateId=="c");
    Check(r.Customers[0].OverdueCount==2);
    Check(r.Customers[0].LongestDelayMinutes==6);
    Check(r.Customers[1].OverdueCount==0);
    Check(r.Customers[1].LongestDelayMinutes==0);
    foreach(var x in r.Customers)
        Console.WriteLine($"10 {x.CustomerId} open={x.Open.Count} overdue={x.OverdueCount} max={x.LongestDelayMinutes}");
}
var history=new[]{new Loan("A","Y",9,12,11),new Loan("A","X",2,7,9)};
for(int m=0;m<=13;m++) {
    var rows=At(F.Pallets,m,history).Customers;
    if(m<2 || m>=11) Check(rows.Count==0);
    else {
        var row=rows.Single();
        Check(row.CustomerId==(m<9?"X":"Y"));
        Check(row.OverdueCount==(m==8?1:0));
        Check(row.LongestDelayMinutes==(m==8?1:0));
        Console.WriteLine($"{m} {row.CustomerId} overdue={row.OverdueCount} max={row.LongestDelayMinutes}");
    }
}
Check(At(F.Pallets,long.MaxValue,new[]{new Loan("A","X",0,1)}).Customers.Single().LongestDelayMinutes==long.MaxValue-1);
Check(At(F.Pallets,0,Array.Empty<Loan>()).Customers.Count==0);
foreach(F? f in new F?[]{null,(F)8,F.None}) {
    var r=At(f,0,null);
    Check(r.Status==(f==F.None?V.Incompatible:V.Unknown));
    Check(r.Customers==null);
}
Invalid<ArgumentNullException>(()=>At(F.Pallets,0,null));
Invalid<ArgumentOutOfRangeException>(()=>At(F.Pallets,-1,loans));
void Bad<T>(params Loan[] entries) where T:Exception =>
    Invalid<T>(()=>At(F.Pallets,0,entries));
Bad<ArgumentException>(default(Loan));
Bad<ArgumentException>(new Loan(" ","X",0,1));
Bad<ArgumentException>(new Loan("A","",0,1));
Bad<ArgumentOutOfRangeException>(new Loan("A","X",-1,1));
Bad<ArgumentOutOfRangeException>(new Loan("A","X",1,1));
Bad<ArgumentOutOfRangeException>(new Loan("A","X",1,2,1));
Bad<ArgumentOutOfRangeException>(new Loan("A","X",2,4,1));
var first=new Loan("A","X",1,3,5);
Bad<ArgumentException>(first,first);
Bad<ArgumentException>(new Loan("A","Y",4,6),first);
Bad<ArgumentException>(new Loan("A","Y",0,1),first);
Console.WriteLine($"PASS {count} assertions");
