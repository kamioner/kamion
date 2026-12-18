using System;
using Game.Gameplay;
using System.Collections.Generic;
using static Game.Gameplay.BilliardCaseDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic club IDs and amounts in grosze.
    public class B6015Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        
        static void DifferentRatesConserveEachClubAndTrip()
        {
            var issues = new[] { new Issue("X", "Z", 301), new Issue("x", "A", 500),
                new Issue("Y", "Z", 799) };
            var scans = new[] { "x", "q", "Y", "q", "Y", "b", "x" };
            var before = Settle(Pallets, issues, Array.Empty<string>());
            Equal(1600L, before.RetainedGrosze);
            Equal(0L, before.RefundedGrosze);
            var original = (string[])scans.Clone();
            for (int i = 0; i < 2; i++)
            {
                var r = Settle(Pallets | CargoFit.Feature.Refrigeration, issues, scans);
                Equal(CargoFit.Verdict.Compatible, r.Verdict);
                Equal(2, r.Clubs.Count);
                Equal("Z", r.Clubs[0].ClubId);
                Equal(799L, r.Clubs[0].RefundedGrosze);
                Equal(301L, r.Clubs[0].RetainedGrosze);
                Equal("A", r.Clubs[1].ClubId);
                Equal(500L, r.Clubs[1].RefundedGrosze);
                Equal(0L, r.Clubs[1].RetainedGrosze);
                foreach (var club in r.Clubs)
                    Equal(club.IssuedGrosze, club.RefundedGrosze + club.RetainedGrosze);
                Equal(1600L, r.IssuedGrosze);
                Equal(1299L, r.RefundedGrosze);
                Equal(301L, r.RetainedGrosze);
                Sequence(new[] { "q", "b" }, r.ForeignIds);
                Sequence(new[] { "q", "Y", "x" }, r.DuplicateIds);
            }
            Sequence(original, scans);
            Sequence(new[] { new Issue("X", "Z", 301), new Issue("x", "A", 500),
                new Issue("Y", "Z", 799) }, issues);
        }

        
        static void MaximumRefundOnlyOnce()
        {
            var r = Settle(Pallets, new[] { new Issue("M", "A", long.MaxValue),
                new Issue("N", "A", 0) }, new[] { "M", "M" });
            Equal(long.MaxValue, r.RefundedGrosze);
            Equal(0L, r.RetainedGrosze);
            Sequence(new[] { "M" }, r.DuplicateIds);
        }

        
        static void RejectsInvalidInputAndTripOverflow()
        {
            var empty = Array.Empty<string>();
            var one = new Issue("X", "A", 1);
            Throws<ArgumentNullException>(() => Settle(Pallets, null, empty));
            Throws<ArgumentNullException>(() => Settle(Pallets, new[] { one }, null));
            Throws<ArgumentException>(() => Settle(Pallets, new[] { default(Issue) }, empty));
            Throws<ArgumentException>(() => Settle(Pallets, new[] { new Issue("X", " ", 1) }, empty));
            Throws<ArgumentException>(() => Settle(Pallets, new[] { one, new Issue("X", "B", 2) }, empty));
            Throws<ArgumentException>(() => Settle(Pallets, new[] { one }, new[] { "X", "" }));
            Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { new Issue("X", "A", -1) }, empty));
            Throws<OverflowException>(() => Settle(Pallets, new[] { one, new Issue("Y", "B", long.MaxValue) }, empty));
        }

        
        static void BlockedCoursesSkipInput()
        {
            Equal(CargoFit.Verdict.Unknown, Settle(null, null, null).Verdict);
            Equal(CargoFit.Verdict.Unknown, Settle((CargoFit.Feature)9, null, null).Verdict);
            var r = Settle(CargoFit.Feature.None, null, null);
            Equal(CargoFit.Verdict.Incompatible, r.Verdict);
            Equal(0, r.Clubs.Count);
            Equal(0L, r.IssuedGrosze);
            Equal(0, r.ForeignIds.Count);
            Equal(0, r.DuplicateIds.Count);
        }

        static int count;
        static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"Expected {expected}, got {actual}");
            count++;
            Console.WriteLine($"{count} PASS {actual}");
        }
        static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        {
            if (!expected.SequenceEqual(actual)) throw new Exception("Sequence mismatch");
            count++;
            Console.WriteLine($"{count} PASS {string.Join(",", actual)}");
        }
        static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch(Exception e) { Equal(typeof(T), e.GetType()); return; }
            throw new Exception("Missing exception");
        }
        static void Main()
        {
            DifferentRatesConserveEachClubAndTrip();
            MaximumRefundOnlyOnce();
            RejectsInvalidInputAndTripOverflow();
            BlockedCoursesSkipInput();
            Console.WriteLine($"PASS {count} assertions");
        }
    }
}
