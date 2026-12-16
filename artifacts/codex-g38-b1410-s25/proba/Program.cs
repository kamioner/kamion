using System;
using Game.Gameplay;

var input = (capacity: 60d, before: 30d, after: 50d, request: 20d, price: 5m);
var snapshot = input;
var first = FuelQuote.Calculate(input.capacity, input.before, input.request, input.price);
var second = FuelQuote.Calculate(input.capacity, input.after, input.request, input.price);
Console.WriteLine($"WORKING_VALUE capacity, before, after, request (l), price (PLN/l) = {input}");
Console.WriteLine($"FuelQuote (l, PLN) = {first} -> {second}");
if (first != (20d, 100m) || second != (10d, 50m)) throw new Exception("FuelQuote");
