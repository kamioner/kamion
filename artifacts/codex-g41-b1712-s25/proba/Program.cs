using System;
using static Game.Gameplay.ChillRecoveryClock;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
var cases = new[] {
    new[] {(8, 15, -20)},
    new[] {(15, 20, 0), (10, 14, -10), (14, 15, 1)},
    new[] {(10, 13, 0), (14, 18, -20)},
    new[] {(19, 25, 0), (15, 19, -20)}
};
Console.WriteLine("WORKING_VALUE [10,20) s, [-20,0] x 0.1 C, 5 s");
int index = 0;
long?[] delays = { 5, 10, null, 10 };
foreach (var data in cases)
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
{
    var samples = Array.ConvertAll(data, x => new Segment(x.Item1, x.Item2, x.Item3));
    var copy = (Segment[])samples.Clone();
    var fit = Evaluate(f, 10, 20, -20, 0, 5, samples);
    long? delay = f == F.Refrigeration ? delays[index++] : null;
    var status = f == null ? Outcome.Unknown : f == F.None ? Outcome.Incompatible :
        delay.HasValue ? Outcome.Confirmed : Outcome.NotConfirmed;
    if (fit != (status, delay) || !System.Linq.Enumerable.SequenceEqual(samples, copy))
        throw new Exception($"Unexpected {fit} or mutated input");
    Console.WriteLine($"{string.Join(" ", data)} {f?.ToString() ?? "null"} => {fit.Status} {fit.DelaySeconds?.ToString() ?? "-"}");
}

void Check(Outcome expected, long? delay, long close, long open, long duration,
    Segment[] samples, int min = 0, int max = 0)
{
    var result = Evaluate(F.Refrigeration, close, open, min, max, duration, samples);
    if (result != (expected, delay)) throw new Exception($"Unexpected {result}");
}
const long m = long.MaxValue;
Check(Outcome.Confirmed, 5, m-5, m, 5, new[] {new Segment(m-6,m,0)});
Check(Outcome.NotConfirmed, null, m-5, m, m, new[] {new Segment(m-6,m,0)});
Check(Outcome.Confirmed, 2, 0, 10, 2, new[] {new Segment(6,10,0), new Segment(0,3,0)});
Check(Outcome.NotConfirmed, null, 0, 10, 3, new[] {new Segment(8,12,0)});
Check(Outcome.NotConfirmed, null, 0, 10, 3, Array.Empty<Segment>());
Check(Outcome.InvalidInput, null, 0, 10, 1, new[] {new Segment(0,5,0), new Segment(4,6,0)});
Check(Outcome.InvalidInput, null, 0, 10, 1, new[] {new Segment(3,3,0)});
Check(Outcome.InvalidInput, null, 0, 10, 1, new[] {new Segment(-1,3,0)});
Check(Outcome.InvalidInput, null, 0, 10, 1, null);
Check(Outcome.InvalidInput, null, 0, 10, 0, Array.Empty<Segment>());
Check(Outcome.InvalidInput, null, 0, 10, 1, Array.Empty<Segment>(), 1, 0);
Check(Outcome.InvalidInput, null, 10, 10, 1, Array.Empty<Segment>());
Console.WriteLine("PASS");
