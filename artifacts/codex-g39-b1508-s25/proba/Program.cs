using static Game.Gameplay.BaySharedStop;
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
void Check(Bay[] input, Status expected, double gap = 1, double length = 12)
{
    if (Find(input, length, 2, 16, 2, gap) != (expected, -1, -1)) throw new Exception(expected.ToString());
}
Check(null, Status.InvalidInput);
Check(Array.Empty<Bay>(), Status.NoFit);
Check(new[] { bays[0] }, Status.Conflict);
Check(new[] { bays[1] }, Status.NoFit);
Check(bays, Status.NoFit, 1.01);
Check(bays, Status.InvalidInput, -1);
Check(bays, Status.InvalidInput, length: 0);
Check(new[] { bays[0], bays[1], new Bay(" ", 17, 3, true) }, Status.InvalidInput);
Check(new[] { new Bay("X", 17, double.NaN, true) }, Status.InvalidInput);
Check(new[] { bays[0], bays[1], bays[1] }, Status.Conflict);
Check(new[] { bays[0], bays[1], new Bay("L", 17, 3, false) }, Status.NoFit);
Console.WriteLine("Invalid, duplicate, conflict, no fit: PASS");

// WORKING_VALUE: two rigs with different limiting axes. Compare all four-slot combinations.
for (int code = 0; code < 625; code++)
{
    int n = code;
    var slots = new Bay[4];
    for (int i = 0; i < slots.Length; i++, n /= 5)
    {
        int kind = n % 5;
        slots[i] = new Bay(i.ToString(), (kind & 1) == 0 ? 13 : 17,
            (kind & 2) == 0 ? 3 : 4, kind != 4);
    }
    var copy = (Bay[])slots.Clone();
    int[] a = Array.FindAll(new[] {0,1,2,3}, i => slots[i].IsFree && TruckBayFit.Fits(slots[i].Length, slots[i].Width, 12, 3, 1));
    int[] b = Array.FindAll(new[] {0,1,2,3}, i => slots[i].IsFree && TruckBayFit.Fits(slots[i].Length, slots[i].Width, 16, 2, 1));
    var expected = (a.Length * b.Length == 0 ? Status.NoFit : Status.Conflict, -1, -1);
    foreach (int i in a)
        foreach (int j in b)
            if (i != j && expected.Item1 != Status.Assigned) expected = (Status.Assigned, i, j);
    if (Find(slots, 12, 3, 16, 2, 1) != expected || !slots.AsSpan().SequenceEqual(copy))
        throw new Exception($"case {code}");
}
Console.WriteLine("625/625 including unchanged input: PASS");
