using System;
using Game.Gameplay;
var used = new double[] {10,25,26};
const decimal price = 6.12345m;
Console.WriteLine("WORKING_VALUE capacity=50 start=30 reserve=5 price=6.12345 PLN/l");
foreach (double u in used)
{
    var q = FuelQuote.Calculate(50,30-u,50,price).Value;
    Console.WriteLine($"FuelQuote used={u} arrival={30-u} added={q.AddedLitres} PLN={q.CostPln}");
}
