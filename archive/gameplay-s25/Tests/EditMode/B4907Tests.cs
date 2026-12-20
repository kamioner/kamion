using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetShelter;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes and ramp IDs.
    public class B4907Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Ramp Open = new Ramp("A", false, new Interval(10, 60));
        static readonly Interval[] Dry = new Interval[0];

        static void Expect((Status Status, Plan? Plan) result, string id, long start, long end, long wait)
        {
            Assert.AreEqual(Status.Planned, result.Status);
            Assert.AreEqual(id, result.Plan.Value.RampId);
            Assert.AreEqual(start, result.Plan.Value.Unloading.Start);
            Assert.AreEqual(end, result.Plan.Value.Unloading.End);
            Assert.AreEqual(wait, result.Plan.Value.WaitMinutes);
        }

        static void Absent(Status status, (Status Status, Plan? Plan) result)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(false, result.Plan.HasValue);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Absent(Status.Unknown, Find(null, -1, 0, null, null));
            Absent(Status.Unknown, Find((CargoFit.Feature)8, 0, 1, new[] { Open }, Dry));
            Absent(Status.Incompatible, Find(CargoFit.Feature.None, -1, 0, null, null));
            Expect(Find(Pallets | CargoFit.Feature.LooseBulk, 0, 10, new[] { Open }, Dry),
                "A", 10, 20, 10);
        }

        [Test]
        public void FinishAtRainStart()
        {
            Expect(Find(Pallets, 15, 10, new[] { Open }, new[] { new Interval(25, 50) }),
                "A", 15, 25, 0);
        }

        [Test]
        public void OverlapNestedAndTouchingRainLeaveExactClosingSlot()
        {
            var rain = new[] { new Interval(25, 40), new Interval(10, 30),
                new Interval(40, 50), new Interval(15, 20) };
            Expect(Find(Pallets, 12, 10, new[] { Open }, rain), "A", 50, 60, 38);
            Assert.AreEqual(25L, rain[0].Start);
        }

        [Test]
        public void CoveredWinsDuringRainButLaterOpeningLosesWhenDry()
        {
            var ramps = new[] { Open, new Ramp("B", true, new Interval(17, 40)) };
            Expect(Find(Pallets, 10, 10, ramps, new[] { new Interval(11, 55) }),
                "B", 17, 27, 7);
            Expect(Find(Pallets, 10, 10, ramps, Dry), "A", 10, 20, 0);
        }

        [Test]
        public void RepeatableOrdinalTieAcrossMidnight()
        {
            var hours = new Interval(1430, 1500);
            var ramps = new[] { new Ramp("a", true, hours), new Ramp("Z", false, hours) };
            for (int i = 0; i < 2; i++)
                Expect(Find(Pallets, 1435, 10, ramps, Dry), "Z", 1435, 1445, 0);
            Assert.AreEqual("a", ramps[0].Id);
        }

        [Test]
        public void CannotCombineDryFragments()
        {
            Absent(Status.Infeasible, Find(Pallets, 10, 25, new[] { Open },
                new[] { new Interval(30, 40) }));
            Absent(Status.Infeasible, Find(Pallets, 60, 1, new[] { Open }, Dry));
            Absent(Status.Infeasible, Find(Pallets, 0, 1, new Ramp[0], Dry));
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidCandidate()
        {
            foreach (var bad in new[] { Open, new Ramp(null, true, Open.Hours),
                new Ramp(" ", false, Open.Hours), new Ramp("B", true, new Interval(-1, 5)),
                new Ramp("B", false, new Interval(5, 5)) })
                Absent(Status.InvalidData, Find(Pallets, 10, 1, new[] { Open, bad }, Dry));
        }

        [Test]
        public void InvalidTimesAndMissingData()
        {
            var ramps = new[] { Open };
            Absent(Status.InvalidData, Find(Pallets, -1, 1, ramps, Dry));
            Absent(Status.InvalidData, Find(Pallets, 0, 0, ramps, Dry));
            Absent(Status.InvalidData, Find(Pallets, 0, -1, ramps, Dry));
            Absent(Status.InvalidData, Find(Pallets, 0, 1, null, Dry));
            Absent(Status.InvalidData, Find(Pallets, 0, 1, ramps, null));
            foreach (var bad in new[] { new Interval(-1, 2), new Interval(3, 2), default(Interval) })
                Absent(Status.InvalidData, Find(Pallets, 0, 1, ramps, new[] { bad }));
        }

        [Test]
        public void OverflowAndLastRepresentableMinute()
        {
            const long max = long.MaxValue;
            var ramps = new[] { new Ramp("X", false, new Interval(max - 5, max)) };
            Absent(Status.InvalidData, Find(Pallets, max - 1, 2, ramps, Dry));
            Absent(Status.Infeasible, Find(Pallets, 0, 6, ramps, Dry));
            Absent(Status.Infeasible, Find(Pallets, 0, 1, ramps, new[] { new Interval(0, max) }));
            Expect(Find(Pallets, 0, 5, ramps, Dry), "X", max - 5, max, max - 5);
        }
    }
}
