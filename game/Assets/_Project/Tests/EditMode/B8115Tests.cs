using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardSplitReceipt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample contracts, payments and simulation minutes.
    public class B8115Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Trip Contract(string id = "T", params string[] plots) =>
            new Trip { Id = id, ClientId = "C", DueGrosze = 100,
                Plots = plots.Length == 0 ? new[] { "P" } : plots };

        private static Entry Pay(string id, string trip, long minute, long amount = 100) =>
            new Entry(id, trip, minute, grosze: amount);

        private static void Invalid(Trip[] trips, params Entry[] history) =>
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, "C", trips, history));

        [Test]
        public void ThreePlotsCountOnceAfterEarlyPayment()
        {
            var trips = new[] { Contract("T", "A", "B", "C") };
            var first = new Entry("1", "T", 0, "A");
            var payment = Pay("2", "T", 1);
            var second = new Entry("3", "T", 2, "B");
            var last = new Entry("4", "T", 3, "C");
            var pending = Evaluate(Pallets, "C", trips, new[] { first, payment, second });
            Assert.AreEqual(0, pending.Receipt.Completed.Count);
            var history = new[] { first, payment, second, last, payment, last };
            for (int i = 0; i < 2; i++)
            {
                var result = Evaluate(Pallets, "C", trips, history);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual(1, result.Receipt.Completed.Count);
                Assert.AreEqual(("T", 3L), result.Receipt.Completed[0]);
                Assert.IsNull(result.Receipt.OffersMinute);
            }
            Assert.AreEqual("A", trips[0].Plots[0]);
            Assert.AreEqual(payment, history[4]);
        }

        [Test]
        public void ThirdPaidTripAfterMidnightUnlocksOnce()
        {
            var trips = new[] { Contract("a"), Contract("Z"), Contract("T"), Contract("D") };
            var history = new[] {
                new Entry("1", "T", 1, "P"), Pay("2", "T", 2, 99),
                Pay("3", "a", 3), Pay("4", "Z", 4),
                new Entry("5", "a", 1439, "P"), new Entry("6", "Z", 1439, "P"),
                Pay("7", "T", 1441, 1), Pay("8", "D", 1442), new Entry("9", "D", 1443, "P")
            };
            var before = Evaluate(Pallets, "C", trips, new ArraySegment<Entry>(history, 0, 6)).Receipt;
            Assert.AreEqual(2, before.Completed.Count);
            Assert.IsNull(before.OffersMinute);
            var after = Evaluate(Pallets, "C", trips, history).Receipt;
            Assert.AreEqual(4, after.Completed.Count);
            Assert.AreEqual(("Z", 1439L), after.Completed[0]);
            Assert.AreEqual(("a", 1439L), after.Completed[1]);
            Assert.AreEqual(("T", 1441L), after.Completed[2]);
            Assert.AreEqual(1441L, after.OffersMinute);
            Assert.AreEqual("a", history[4].TripId);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128,
                CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var result = Evaluate(feature, null, null, null);
                Assert.AreEqual(feature == null || feature == (CargoFit.Feature)128
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, result.Status);
                Assert.IsNull(result.Receipt);
            }
        }

        [Test]
        public void RejectsBadContracts()
        {
            var trip = Contract();
            Invalid(new[] { trip, Contract() });
            Invalid(new[] { Contract("T", "P", "P") });
            Invalid(new[] { Contract(" ") });
            Invalid(new[] { Contract("T", "") });
            Invalid(new Trip[] { null });
            trip.ClientId = "c";
            Invalid(new[] { trip });
            trip.ClientId = "C";
            trip.Plots = Array.Empty<string>();
            Invalid(new[] { trip });
            trip = Contract();
            trip.DueGrosze = 0;
            Invalid(new[] { trip });
            Invalid(null);
            Invalid(new[] { trip }, null);
        }

        [Test]
        public void RejectsForeignIdsConflictsAndTimeReversal()
        {
            var trips = new[] { Contract(), Contract("U") };
            var sign = new Entry("1", "T", 2, "P");
            Invalid(trips, default(Entry));
            Invalid(trips, Pay("2", "t", 1));
            Invalid(trips, new Entry("1", "T", 0, "p"));
            Invalid(trips, sign, new Entry("1", "U", 2, "P"));
            Invalid(trips, sign, new Entry("1", "T", 3, "P"));
            Invalid(trips, sign, new Entry("2", "T", 2, "P"));
            Invalid(trips, sign, Pay("1", "T", 2));
            Invalid(trips, Pay("1", "T", 0, 1), Pay("1", "T", 0, 2));
            Invalid(trips, sign, Pay("2", "T", 1));
            Invalid(trips, Pay("2", "T", -1));
            Invalid(trips, new Entry("2", "T", 0, "P", 1));
            Invalid(trips, Pay("2", "T", 0, 0));
            Invalid(trips, Pay("2", "T", 0, -1));
        }

        [Test]
        public void MaximumAmountAndMinuteDoNotWrap()
        {
            var trips = new[] { Contract() };
            trips[0].DueGrosze = long.MaxValue;
            var first = Pay("1", "T", 0, long.MaxValue - 1);
            Invalid(trips, first, Pay("2", "T", 1, 2));
            var history = new[] { first, new Entry("3", "T", 0, "P"), Pay("2", "T", long.MaxValue, 1) };
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, "C", trips, history).Receipt.Completed[0].Minute);
        }
    }
}
