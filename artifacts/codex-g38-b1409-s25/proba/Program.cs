using System;
using Game.Gameplay;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE capacity=50 current=40 request=20 reserve=5 price=6.12345 PLN/l");
foreach (double route in new[] {42d, 45d, 46d})
{
    var volume = RefuelVolume.Calculate(50, 40, 20);
    var quote = FuelQuote.Calculate(50, 40, 20, 6.12345m);
    Console.WriteLine($"route={route} baseline (added,final)={volume} (added,PLN)={quote}");
    if (volume != (10d, 50d) || quote != (10d, 61.2345m)) throw new Exception("baseline");
}
