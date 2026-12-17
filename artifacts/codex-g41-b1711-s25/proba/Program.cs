using System;
using Model = Game.Gameplay.ChillPowerInterruptions;
using P = Game.Gameplay.ChillPowerInterruptions.Period;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using System.Linq;

namespace Game.Tests.EditMode
{
    public class B1711Tests
    {
        private static void AreEqual(object expected, object actual)
        {
            if (!Equals(expected, actual))
                throw new Exception($"Expected {expected}, got {actual}");
        }

        private static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new Exception($"Expected {typeof(T)}");
        }

        public static void Main()
        {
            Console.WriteLine("WORKING_VALUE trip=[10,40) threshold=5 s");
            var tests = new B1711Tests();
            tests.DeclarationGatesCalculation();
            tests.SeamlessSwitch();
            tests.ShortGapsDoNotAccumulate();
            tests.NoPower();
            tests.ClipOverlapsAndKeepFirstExactThreshold();
            tests.FirstShortGapThenLongTail();
            tests.ExtremeTimes();
            tests.RejectInvalidInput();
            Console.WriteLine("PASS 8 groups");
        }

        private const F R = F.Refrigeration;
        private static readonly P Trip = new P(10, 40);
        private static readonly P[] Empty = Array.Empty<P>();

        private static void Check(P trip, P[] gen, P[] shore, long limit, long? first, params P[] gaps)
        {
            static string Format(System.Collections.Generic.IEnumerable<P> periods) =>
                string.Join(",", periods.Select(p => $"[{p.Start},{p.End})"));
            foreach (F? f in new F?[] { null, F.None, R })
            {
                var r = Model.Evaluate(f, trip, gen, shore, limit);
                AreEqual(f == null ? V.Unknown : f == F.None ? V.Incompatible : V.Compatible, r.Status);
                Console.WriteLine($"trip=[{trip.Start},{trip.End}) limit={limit} G={Format(gen)} S={Format(shore)} declared={f?.ToString() ?? "null"} {r.Status} gaps={Format(r.Gaps)} first={r.FirstThresholdAt}");
            }
            var result = Model.Evaluate(R, trip, gen, shore, limit);
            AreEqual(V.Compatible, result.Status);
            AreEqual(first, result.FirstThresholdAt);
            AreEqual(gaps.Length, result.Gaps.Count);
            for (int i = 0; i < gaps.Length; i++)
                AreEqual(gaps[i], result.Gaps[i]);
        }

        public void DeclarationGatesCalculation()
        {
            foreach (F? f in new F?[] { null, F.None, (F)8 })
            {
                var result = Model.Evaluate(f, default, null, null, 0);
                AreEqual(f == F.None ? V.Incompatible : V.Unknown, result.Status);
                AreEqual(0, result.Gaps.Count);
                AreEqual(null, result.FirstThresholdAt);
            }
        }

        public void SeamlessSwitch()
        {
            Check(Trip, new[] { new P(10, 25) }, new[] { new P(25, 40) }, 5, null);
        }

        public void ShortGapsDoNotAccumulate()
        {
            var gen = new[] { new P(28, 40), new P(10, 15) };
            Check(Trip, gen, new[] { new P(19, 24) }, 5, null, new P(15, 19), new P(24, 28));
            AreEqual(new P(28, 40), gen[0]);
            AreEqual(new P(10, 15), gen[1]);
        }

        public void NoPower()
        {
            Check(Trip, Empty, Empty, 5, 15, Trip);
        }

        public void ClipOverlapsAndKeepFirstExactThreshold()
        {
            Check(Trip, new[] { new P(0, 14), new P(20, 23), new P(32, 50) },
                new[] { new P(12, 15), new P(12, 15), new P(21, 22), new P(40, 60) },
                5, 20, new P(15, 20), new P(23, 32));
        }

        public void FirstShortGapThenLongTail()
        {
            Check(Trip, Empty, new[] { new P(11, 30) }, 5, 35, new P(10, 11), new P(30, 40));
        }

        public void ExtremeTimes()
        {
            var trip = new P(long.MaxValue - 5, long.MaxValue);
            Check(trip, Empty, Empty, 5, long.MaxValue, trip);
            Check(trip, Empty, Empty, long.MaxValue, null, trip);
        }

        public void RejectInvalidInput()
        {
            Throws<ArgumentNullException>(() => Model.Evaluate(R, Trip, null, Empty, 5));
            Throws<ArgumentNullException>(() => Model.Evaluate(R, Trip, Empty, null, 5));
            Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, Trip, Empty, Empty, 0));
            Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, default, Empty, Empty, 5));
            Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, Trip, new[] { new P(-1, 1) }, Empty, 5));
            Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, Trip, Empty, new[] { new P(9, 8) }, 5));
        }
    }
}
