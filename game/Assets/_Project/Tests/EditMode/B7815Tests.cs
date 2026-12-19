using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfReturn;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example inputs.
    public class B7815Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Depot Base(string id, int slots = 2, long arrival = 1435,
            long open = 1440, long close = 1450, long unload = 10, long fee = 0, int ml = 0)
            => new Depot(id, slots, arrival, open, close, unload, fee, ml);

        [Test]
        public void CheapestFeasibleTotalWaitsUntilMidnightAndFinishesAtClosing()
        {
            var result = Choose(Pallets | CargoFit.Feature.Refrigeration, 2, 501, new[]
            {
                Base("full", slots: 1), Base("late", arrival: 1441),
                Base("low-fee", fee: 1, ml: 1000), Base("best", fee: 100, ml: 500),
                Base("low-fuel", fee: 352)
            });
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            var best = result.Best.Value;
            Assert.That(best.Id, Is.EqualTo("best"));
            Assert.That(best.WaitMinutes, Is.EqualTo(5));
            Assert.That(best.Start, Is.EqualTo(1440));
            Assert.That(best.Finish, Is.EqualTo(1450));
            Assert.That(best.FuelGrosze, Is.EqualTo(251));
            Assert.That(best.TotalGrosze, Is.EqualTo(351));
        }

        [TestCase(499, 0)]
        [TestCase(500, 1)]
        [TestCase(501, 1)]
        [TestCase(1500, 2)]
        public void RoundOnce(int ml, int expected)
        {
            var best = Choose(Pallets, 2, 1, new[] { Base("A", ml: ml) }).Best.Value;
            Assert.That(best.FuelGrosze, Is.EqualTo(expected));
        }

        [Test]
        public void RoundedTieUsesOrdinalIdRegardlessOfOrderOrArrival()
        {
            var a = Base("a", fee: 1);
            var z = Base("Z", arrival: 1442, close: 1460, ml: 500);
            var input = new[] { a, z };
            var first = Choose(Pallets, 1, 1, input);
            Assert.That(input, Is.EqualTo(new[] { a, z }));
            Assert.That(first.Best.Value.Id, Is.EqualTo("Z"));
            Assert.That(first.Best.Value.WaitMinutes, Is.Zero);
            Assert.That(Choose(Pallets, 1, 1, input), Is.EqualTo(first));
            Assert.That(Choose(Pallets, 1, 1, new[] { z, a }), Is.EqualTo(first));
        }

        [Test]
        public void NoRoomOrTimeIsInfeasibleEvenAtMaximumMinute()
        {
            var result = Choose(Pallets, 2, 1, new[]
            {
                Base("A", slots: 0), Base("B", arrival: 1450),
                Base("C", arrival: long.MaxValue - 1, close: long.MaxValue)
            });
            Assert.That(result.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(result.Best, Is.Null);
            Assert.That(Choose(Pallets, 2, 1, new Depot[0]).Status, Is.EqualTo(Outcome.Infeasible));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[]
                { null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var result = Choose(declared, 0, 0, null);
                var expected = declared == null || declared == (CargoFit.Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible;
                Assert.That(result.Fit, Is.EqualTo(expected));
                Assert.That(result.Status, Is.Null);
                Assert.That(result.Best, Is.Null);
            }
        }

        [Test]
        public void InvalidDefinitionsDiscardEarlierChoice()
        {
            foreach (var bad in new[]
            {
                Base(null), Base(" "), Base(" B"), Base("A", slots: 0), Base("B", slots: -1),
                Base("B", arrival: -1), Base("B", open: -1), Base("B", close: 1440),
                Base("B", unload: 0), Base("B", fee: -1), Base("B", ml: -1),
                Base("B", fee: long.MaxValue, ml: 1000)
            })
            {
                var result = Choose(Pallets, 1, 1, new[] { Base("A"), bad });
                Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(result.Best, Is.Null);
            }
        }

        [Test]
        public void InvalidRequest()
        {
            var input = new[] { Base("A") };
            Assert.That(Choose(Pallets, 1, 1, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Choose(Pallets, 0, 1, input).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Choose(Pallets, 1, 0, input).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void WideProductAndExactMaximumTotal()
        {
            var depot = Base("A", fee: long.MaxValue - 3000000000L, ml: 1500000000);
            var best = Choose(Pallets, 1, 2000, new[] { depot }).Best.Value;
            Assert.That(best.TotalGrosze, Is.EqualTo(long.MaxValue));
        }
    }
}
