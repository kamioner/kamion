using System;
using Game.Gameplay;
using static Game.Gameplay.DockTransferBay;
using Feature = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
foreach (var d in new Feature?[] { null, Feature.None, Feature.Pallets })
    Console.WriteLine($"{d?.ToString() ?? "null"} -> {CargoFit.Check(Feature.Pallets,d).Status}");
int count = 0;
void Check(Result result, Status expected, string id = null, long? start = null, long? end = null)
{
    Console.WriteLine($"{++count} {result.State} {result.BayId} {result.Slot?.Start} {result.Slot?.End}".TrimEnd());
    if (expected != result.State || id != result.BayId || start != result.Slot?.Start ||
        end != result.Slot?.End) throw new Exception("Mismatch");
}
void Equal(long x, long y) { if (x != y) throw new Exception("Mutation"); }
static Bay Open(string id) => new Bay(id, new[] { new Interval(0, 30) },
            System.Array.Empty<Interval>());
{
            Check(Find(null, 5, 10, null), Status.Unknown);
            Check(Find(Feature.None, 5, 10, null), Status.Incompatible);
            Check(Find(Feature.Pallets, 5, 10, new[] { Open("A") }), Status.Available, "A", 5, 15);
        }
{
            var busy = new[] { new Interval(25, 30), new Interval(4, 6),
                new Interval(0, 12), new Interval(10, 15) };
            var bays = new[] { new Bay("B", Open("B").Windows, busy) };
            Check(Find(Feature.Pallets, 2, 10, bays), Status.Available, "B", 15, 25);
            Check(Find(Feature.Pallets, 2, 11, bays), Status.NoSlot);
            Equal(25L, busy[0].Start);
        }
{
            var windows = new[] { new Interval(20, 30), new Interval(0, 5), new Interval(15, 20) };
            var bay = new Bay("A", windows, new[] { new Interval(2, 16) });
            Check(Find(Feature.Pallets, 0, 12, new[] { bay }), Status.Available, "A", 16, 28);
            Check(Find(Feature.Pallets, 0, 12, new[] { bay, Open("a"), Open("Z") }),
                Status.Available, "Z", 0, 12);
            Check(Find(Feature.Pallets, 0, 12, new[] { Open("Z"), Open("a"), bay }),
                Status.Available, "Z", 0, 12);
            Equal(20L, windows[0].Start);
        }
{
            var p = Feature.Pallets;
            Check(Find(p, 0, 1, null), Status.InvalidInput);
            Check(Find(p, -1, 1, new[] { Open("A") }), Status.InvalidInput);
            Check(Find(p, 0, 0, new[] { Open("A") }), Status.InvalidInput);
            Check(Find(p, 0, 1, new[] { Open("A"), Open("A") }), Status.InvalidInput);
            Check(Find(p, 0, 1, new[] { new Bay("B", Open("B").Windows,
                new[] { new Interval(2, 2) }) }), Status.InvalidInput);
            const long max = long.MaxValue;
            var bays = new[] { new Bay("X", new[] { new Interval(0, max) }, Open("X").Reservations) };
            Check(Find(p, max - 1, 2, bays), Status.NoSlot);
            Check(Find(p, max - 1, 1, bays), Status.Available, "X", max - 1, max);
        }
var rng = new Random(2109);
Interval[] Ranges() => Array.ConvertAll(new int[rng.Next(8)], _ => {
    int t = rng.Next(30);
    return new Interval(t,t+rng.Next(1,12));
});
bool Contains(Interval[] ranges, int t) => Array.Exists(ranges, r => r.Start <= t && t < r.End);
for (int n=0; n<10000; n++)
{
    var b = new Bay("B",Ranges(),Ranges());
    int arrival=rng.Next(30), duration=rng.Next(1,12);
    int? first=null;
    for (int t=arrival; t<=40; t++)
    {
        bool ok=true;
        for (int m=t; m<t+duration; m++)
            ok &= Contains(b.Windows,m) && !Contains(b.Reservations,m);
        if (ok) { first=t; break; }
    }
    var r=Find(Feature.Pallets,arrival,duration,new[]{b});
    if (r.Slot?.Start!=first || r.Slot?.End!=first+duration ||
        r.State!=(first.HasValue?Status.Available:Status.NoSlot)) throw new Exception($"case {n}");
}
Console.WriteLine("PASS 10000 schedules + " + count + " fixed cases + 2 input order checks");
