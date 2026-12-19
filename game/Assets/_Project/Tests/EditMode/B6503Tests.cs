using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CinemaFrame;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All example dimensions and stocks are WORKING_VALUE.
    public class B6503Tests
    {
        [Test]
        public void LongestLeavesAnUnfillableGap()
        {
            var result = Solve(1000, new[] { new Segment("L", 700), new Segment("M", 500, 2) },
                Pallets | Refrigeration);
            Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Assembled));
            Assert.That(result.Selection.Id, Is.EqualTo("M"));
            Assert.That(result.Selection.Quantity, Is.EqualTo(2));
            Assert.That(result.Selection.Next, Is.Null);
        }

        [Test]
        public void CountPrecedesAlphabet()
        {
            var plan = Solve(12, new[] { new Segment("a", 4, 3), new Segment("z", 6, 2) }, Pallets).Selection;
            Assert.That(plan.Count, Is.EqualTo(2));
            Assert.That(plan.Id, Is.EqualTo("z"));
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesStockUntouched()
        {
            var stock = new[] { new Segment("a", 5, 2), new Segment("Z", 5), new Segment("A", 5, 2) };
            var original = (Segment[])stock.Clone();
            var first = Solve(15, stock, Pallets).Selection;
            var again = Solve(15, stock, Pallets).Selection;
            Assert.That(stock, Is.EqualTo(original));
            Assert.That(first.Id, Is.EqualTo("A"));
            Assert.That(first.Quantity, Is.EqualTo(2));
            Assert.That(first.Next.Id, Is.EqualTo("Z"));
            Assert.That(again.Id, Is.EqualTo(first.Id));
            Assert.That(again.Quantity, Is.EqualTo(first.Quantity));
            Assert.That(again.Next.Id, Is.EqualTo(first.Next.Id));
        }

        [Test]
        public void DifferentLengthsTie()
        {
            var plan = Solve(10, new[] { new Segment("B", 5, 2), new Segment("Z", 8),
                new Segment("A", 2) }, Pallets).Selection;
            Assert.That(plan.Id, Is.EqualTo("A"));
            Assert.That(plan.Next.Id, Is.EqualTo("Z"));
        }

        [Test]
        public void CannotCutOrExceedStock()
        {
            var result = Solve(10, new[] { new Segment("x", 5), new Segment("y", 11),
                new Segment("z", 5, 0), new Segment("w", 6) }, Pallets);
            Assert.That(result.Status, Is.EqualTo(Outcome.Impossible));
            Assert.That(result.Selection, Is.Null);
            Assert.That(Solve(1, new Segment[0], Pallets).Status, Is.EqualTo(Outcome.Impossible));
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenAfterExactMatch()
        {
            Assert.That(Solve(1, null, Pallets).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Solve(0, new Segment[0], Pallets).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Solve(-1, new Segment[0], Pallets).Status, Is.EqualTo(Outcome.InvalidData));
            foreach (var bad in new[] { new Segment(null, 1), new Segment("", 1), new Segment(" ", 1),
                new Segment(" A", 1), new Segment("A", 2), new Segment("B", 0),
                new Segment("B", -1), new Segment("B", 1, -1) })
            {
                var result = Solve(1, new[] { new Segment("A", 1), bad }, Pallets);
                Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(result.Selection, Is.Null);
            }
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, None, LooseBulk })
            {
                var result = Solve(1, new[] { new Segment("A", 1) }, declared);
                var expected = declared == None || declared == LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Assert.That(result.Verdict, Is.EqualTo(expected));
                Assert.That(result.Status, Is.Null);
                Assert.That(result.Selection, Is.Null);
            }
        }

        [Test]
        public void ExtremeLengthsAndCountsDoNotWrap()
        {
            const int max = int.MaxValue;
            var plan = Solve(max, new[] { new Segment("A", max - 1, max),
                new Segment("B", max, max) }, Pallets).Selection;
            Assert.That(plan.Id, Is.EqualTo("B"));
            Assert.That(plan.Count, Is.EqualTo(1));
            Assert.That(Solve(max, new[] { new Segment("C", 1, max) }, Pallets).Selection.Quantity,
                Is.EqualTo(max));
        }
    }
}
