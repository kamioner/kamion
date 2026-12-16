using System;
using Game.Gameplay;

var lengths = new[] { 17d, 13d };
const double margin = 1;
Console.WriteLine("WORKING_VALUE m: free L=17x3 S=13x3, rigs=12x2,16x2 margin=1");
int first = Array.FindIndex(lengths, l => TruckBayFit.Fits(l, 3, 12, 2, margin));
int second = Array.FindIndex(lengths, first + 1, l => TruckBayFit.Fits(l, 3, 16, 2, margin));
Console.WriteLine($"Greedy: ({first},{second})");
if (first != 0 || second != -1) throw new Exception();
var bays = new[] { new BaySharedStop.Bay("L", lengths[0], 3, true), new BaySharedStop.Bay("S", lengths[1], 3, true) };
var result = BaySharedStop.Find(bays, 12, 2, 16, 2, margin);
Console.WriteLine(result);
if (result != (BaySharedStop.Status.Assigned, 1, 0)) throw new Exception();
