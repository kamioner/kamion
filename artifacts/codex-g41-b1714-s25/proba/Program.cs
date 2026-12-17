using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillHandoverDelta;

internal static class Program
{
        private const F Cold = F.Refrigeration;
        private static readonly Reading[] A = { new Reading(101, 110, 50), new Reading(100, 101, -17) };
        private static readonly Reading[] B = { new Reading(95, 101, -20) };
        private static int count;

        private static void Require(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            count++;
        }

        public static void Main()
        {
            Console.WriteLine("WORKING_VALUE: handover=100s gap<=5s tolerance=3 tenths; B=(95,101,-20)");
            foreach (var (declared, expiry, expected) in new (F?, int, Verdict)[] {
                (null,101,Verdict.Unknown), (F.None,101,Verdict.Incompatible),
                (Cold,101,Verdict.Match), (Cold,100,Verdict.MissingPair) })
            {
                var second = Math.Min(100, expiry - 1);
                var readings = new[] { A[0], new Reading(second, expiry, -17) };
                var fit = CargoFit.Check(Cold, declared);
                var result = Check(declared, 100, 5, 3, readings, B);
                Console.WriteLine($"{declared?.ToString() ?? "null"} A=[(101,110,50),({second},{expiry},-17)] {fit.Status} => {result.Status} gap={result.GapSeconds} delta={result.DeltaTenthsC}");
                Require(result.Status == expected, "comparison");
            }
            EquipmentFirst();
            LatestAtBothLimits();
            ExpiryAndFuture();
            GapBeforeTemperature();
            InvalidInput();
            TieOrder();
            WideDifferences();
            Console.WriteLine($"PASS {count} assertions");
        }

        private static void EquipmentFirst()
        {
            Require(Check(null, -1, -1, -1, null, null).Status == Verdict.Unknown, nameof(EquipmentFirst));
            Require(Check(F.None, -1, -1, -1, null, null).Status == Verdict.Incompatible, nameof(EquipmentFirst));
            Require(Check((F)8, 100, 5, 3, A, B).Status == Verdict.Unknown, nameof(EquipmentFirst));
        }

        private static void LatestAtBothLimits()
        {
            var result = Check(Cold, 100, 5, 3, A, B);
            Require(result.Status == Verdict.Match && result.GapSeconds == 5 && result.DeltaTenthsC == 3, nameof(LatestAtBothLimits));
            Require(result.Sender.Value.Second == 100 && result.Receiver.Value.Second == 95, nameof(LatestAtBothLimits));
            Require(A[0].Second == 101 && A[1].Second == 100, nameof(LatestAtBothLimits));
            Require(Check(Cold, 100, 5, 2, A, B).Status == Verdict.Mismatch, nameof(LatestAtBothLimits));
            Require(Check(Cold, 100, 0, 0, B, B).Status == Verdict.Match, nameof(LatestAtBothLimits));
        }

        private static void ExpiryAndFuture()
        {
            var missing = Check(Cold, 100, 5, 3, new[] { A[0], new Reading(99, 100, -17) }, B);
            Require(missing.Status == Verdict.MissingPair && !missing.Sender.HasValue && missing.Receiver.HasValue, nameof(ExpiryAndFuture));
            Require(Check(Cold, 100, 5, 3, A, new Reading[0]).Status == Verdict.MissingPair, nameof(ExpiryAndFuture));
            Require(Check(Cold, 100, 5, 3, new[] { B[0], new Reading(99, 100, 7) }, B).Status == Verdict.Match, nameof(ExpiryAndFuture));
        }

        private static void GapBeforeTemperature()
        {
            var result = Check(Cold, 100, 4, 0, B, new[] { A[1], B[0] });
            Require(result.Status == Verdict.GapExceeded && result.GapSeconds == 5 && !result.DeltaTenthsC.HasValue, nameof(GapBeforeTemperature));
        }

        private static void InvalidInput()
        {
            Require(Check(Cold, -1, 0, 0, A, B).Status == Verdict.InvalidInput, nameof(InvalidInput));
            Require(Check(Cold, 100, -1, 0, A, B).Status == Verdict.InvalidInput, nameof(InvalidInput));
            Require(Check(Cold, 100, 0, -1, A, B).Status == Verdict.InvalidInput, nameof(InvalidInput));
            Require(Check(Cold, 100, 0, 0, null, B).Status == Verdict.InvalidInput, nameof(InvalidInput));
            Require(Check(Cold, 100, 0, 0, A, new[] { new Reading(-1, 101, 0) }).Status == Verdict.InvalidInput, nameof(InvalidInput));
            Require(Check(Cold, 100, 0, 0, A, new[] { new Reading(99, 99, 0) }).Status == Verdict.InvalidInput, nameof(InvalidInput));
        }

        private static void TieOrder()
        {
            var other = new Reading(95, 102, 3);
            Require(Check(Cold, 100, 5, 3, new[] { other, B[0] }, A).Status == Verdict.InvalidInput, nameof(TieOrder));
            Require(Check(Cold, 100, 5, 3, new[] { B[0], other }, A).Status == Verdict.InvalidInput, nameof(TieOrder));
            Require(Check(Cold, 100, 5, 3, new[] { B[0], other, A[1] }, A).Status == Verdict.Match, nameof(TieOrder));
            Require(Check(Cold, 100, 5, 3, new[] { A[1], other, B[0] }, A).Status == Verdict.Match, nameof(TieOrder));
        }

        private static void WideDifferences()
        {
            var low = new[] { new Reading(0, long.MaxValue, int.MinValue) };
            var high = new[] { new Reading(long.MaxValue - 1, long.MaxValue, int.MaxValue) };
            var result = Check(Cold, long.MaxValue - 1, long.MaxValue, int.MaxValue, low, high);
            Require(result.Status == Verdict.Mismatch && result.DeltaTenthsC == 4294967295L, nameof(WideDifferences));
            Require(result.GapSeconds == long.MaxValue - 1, nameof(WideDifferences));
        }
}
