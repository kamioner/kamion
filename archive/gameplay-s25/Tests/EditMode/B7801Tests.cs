using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfLayout;

namespace Game.Tests.EditMode
{
    public class B7801Tests
    {
        // WORKING_VALUE: workshop fixture in traversal order.
        private static readonly Panel Start = new Panel("S", 0);
        private static readonly Panel Bend = new Panel("B", 90);
        private static readonly Panel Hole = new Panel("H", 359);
        private static Panel[] Plan() => new[] { Start, Bend, Hole };

        private static void Verify(Panel[] plan, Panel[] received, Outcome status,
            int? index = null, Panel? expected = null, Panel? actual = null)
        {
            var check = MiniGolfLayout.Check(CargoFit.Feature.Pallets, plan, received);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Verdict);
            Assert.AreEqual(true, check.Result.HasValue);
            var result = check.Result.Value;
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(index, result.Index);
            Assert.AreEqual(expected, result.Expected);
            Assert.AreEqual(actual, result.Actual);
        }

        [Test]
        public void ExactOrder() => Verify(Plan(), Plan(), Outcome.Match);

        [Test]
        public void SwappedNeighboursRepeatWithoutMutation()
        {
            var plan = Plan();
            var received = new[] { Start, Hole, Bend };
            for (int i = 0; i < 2; i++)
                Verify(plan, received, Outcome.WrongId, 1, Bend, Hole);
            for (int i = 0; i < plan.Length; i++)
            {
                Assert.AreEqual(Plan()[i], plan[i]);
                Assert.AreEqual(new[] { Start, Hole, Bend }[i], received[i]);
            }
        }

        [Test]
        public void RotationBeforeLaterMissingPanel()
        {
            var rotated = new Panel("B", 180);
            Verify(Plan(), new[] { Start, rotated }, Outcome.WrongOrientation, 1, Bend, rotated);
        }

        [Test]
        public void ExtraExpectsEnd()
        {
            var extra = new Panel("X", 0);
            Verify(Plan(), new[] { Start, Bend, Hole, extra }, Outcome.Extra, 3, null, extra);
        }

        [Test]
        public void MissingEnd() => Verify(Plan(), new[] { Start, Bend }, Outcome.Missing, 2, Hole);

        [Test]
        public void EmptyDelivery() => Verify(Plan(), new Panel[0], Outcome.Missing, 0, Start);

        [Test]
        public void CaseSensitiveId()
        {
            var lower = new Panel("s", 0);
            Verify(Plan(), new[] { lower }, Outcome.WrongId, 0, Start, lower);
        }

        [Test]
        public void InvalidLists()
        {
            Verify(null, Plan(), Outcome.InvalidData);
            Verify(Plan(), null, Outcome.InvalidData);
            Verify(new Panel[0], new Panel[0], Outcome.InvalidData);
        }

        [Test]
        public void DuplicateIdsEvenAfterMismatch()
        {
            Verify(new[] { Start, Start }, Plan(), Outcome.InvalidData);
            Verify(Plan(), new[] { Hole, new Panel("H", 0) }, Outcome.InvalidData);
        }

        [Test]
        public void BadIds()
        {
            foreach (string id in new[] { null, "", " ", " B" })
                Verify(Plan(), new[] { new Panel(id, 0) }, Outcome.InvalidData);
        }

        [Test]
        public void BadAngles()
        {
            foreach (int angle in new[] { int.MinValue, -1, 360, int.MaxValue })
                Verify(new[] { new Panel("S", angle) }, Plan(), Outcome.InvalidData);
        }

        [Test]
        public void UnknownBeforeValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var check = MiniGolfLayout.Check(feature, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, check.Verdict);
                Assert.AreEqual(false, check.Result.HasValue);
            }
        }

        [Test]
        public void IncompatibleBeforeValidation()
        {
            var check = MiniGolfLayout.Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, check.Verdict);
            Assert.AreEqual(false, check.Result.HasValue);
        }
    }
}
