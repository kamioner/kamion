using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrienteerNight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample IDs, payment times and amounts.
    public class B8015Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [Test]
        public void MidnightAndThirdPayment()
        {
            var trips = new[] {
                new Trip("four", "K", 2879, 40, true),
                new Trip("one", "K", 0, 10, true),
                new Trip("two", "K", 1439, 20, true),
                new Trip("three", "K", 1440, 30, true),
                new Trip("five", "K", 2880, 50, true)
            };
            var result = Summarize(Load, 1, 3, trips);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Ready));
            Assert.That(result.Value.TripIds, Is.EqualTo(new[] { "three", "four" }));
            Assert.That(result.Value.RevenueGrosze, Is.EqualTo(70L));
            Assert.That(result.Value.NewRegularClientIds, Is.EqualTo(new[] { "K" }));
            Assert.That(Summarize(Load, 0, 3, trips).Value.RevenueGrosze, Is.EqualTo(30L));
            var next = Summarize(Load, 2, 3, trips).Value;
            Assert.That(next.RevenueGrosze, Is.EqualTo(50L));
            Assert.That(next.NewRegularClientIds, Is.Empty);
        }

        [Test]
        public void StableEventsAndIndependentClients()
        {
            var trips = new[] {
                new Trip("late", "A", 9, 10, true),
                new Trip("z", "a", 1, 20, true),
                new Trip("Z", "A", 1, 30, true),
                new Trip("due", "A", null, 40, true),
                new Trip("failed", "A", 0, 5, false)
            };
            var before = (Trip[])trips.Clone();
            for (int i = 0; i < 2; i++)
            {
                var report = Summarize(Load, 0, 1, trips).Value;
                Assert.That(report.TripIds, Is.EqualTo(new[] { "failed", "z", "Z", "late" }));
                Assert.That(report.NewRegularClientIds, Is.EqualTo(new[] { "a", "A" }));
                Assert.That(report.RevenueGrosze, Is.EqualTo(65L));
                Assert.That(trips, Is.EqualTo(before));
            }
            Assert.That(Summarize(Load, 0, 3, trips).Value.NewRegularClientIds, Is.Empty);
        }

        [Test]
        public void CargoFirst()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict verdict)
        {
            var result = Summarize(declared, -1, 0, null);
            Assert.That(result.Fit, Is.EqualTo(verdict));
            Assert.That(result.Status, Is.EqualTo(Outcome.Blocked));
            Assert.That(result.Value, Is.Null);
        }

        [Test]
        public void InvalidHistoryAndOverflow()
        {
            var max = new Trip("x", "k", 0, long.MaxValue, true);
            Invalid(0, 3, null);
            Invalid(-1, 3, max);
            Invalid(long.MaxValue, 3, max);
            Invalid(0, 0, max);
            Invalid(0, 3, new Trip(" ", "k", 0, 1, true));
            Invalid(0, 3, new Trip("x", null, 0, 1, true));
            Invalid(0, 3, new Trip("x", "k", -1, 1, true));
            Invalid(0, 3, new Trip("x", "k", 0, -1, true));
            Invalid(0, 3, max, new Trip("x", "b", 1440, 1, true));
            Invalid(0, 3, max, new Trip("y", "b", 1, 1, true));
            Assert.That(Summarize(Load, 0, 3, new[] { max }).Value.RevenueGrosze, Is.EqualTo(long.MaxValue));
            Assert.That(Summarize(Load, 0, 3, new Trip[0]).Value.TripIds, Is.Empty);
        }

        private static void Invalid(long day, int threshold, params Trip[] trips)
        {
            var result = Summarize(Load, day, threshold, trips);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Value, Is.Null);
        }
    }
}
