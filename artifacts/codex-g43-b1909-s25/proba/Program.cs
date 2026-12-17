using System;
using Game.Gameplay;

var rows = new[] { ("C", 10, 4), ("a", 9, 3), ("Z", 9, 2) };
Console.WriteLine("WORKING_VALUE F/K Pallets t=10 (ID, termin, szt.) " + string.Join(" ", rows));
foreach (int stock in new[]{3, 11})
{
    int left = stock, late = 0;
    Console.Write($"FIFO {stock}");
    foreach (var (id, due, qty) in rows)
    {
        int used = Math.Min(left, qty);
        left -= used;
        if (due < 10) late += qty - used;
        Console.Write($" {id}={used}");
    }
    Console.WriteLine($" zalegle={late} wolne={left}");
}
