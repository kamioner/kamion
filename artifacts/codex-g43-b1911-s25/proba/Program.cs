using System;
using System.Linq;

// WORKING_VALUE, sekundy [0,10), X 20 gr, Y 30 gr, limit 100 szt.
var input = new[] {
    ("A", "7", 0, new[]{("X",1L),("Y",2L),("X",2L)}),
    ("A", "7", 1, new[]{("Y",2L),("X",3L)}),
    ("B", "7", 2, new[]{("X",4L)}),
    ("A", "7", 9, new[]{("X",4L),("Y",1L)})
};
foreach (int n in new[]{3,4})
{
    var rows = input.Take(n).SelectMany(r=>r.Item4);
    long x = rows.Where(r=>r.Item1=="X").Sum(r=>r.Item2);
    long y = rows.Where(r=>r.Item1=="Y").Sum(r=>r.Item2);
    Console.WriteLine($"WORKING_VALUE baza n={n} X={x} Y={y} gr={20*x+30*y}");
}
