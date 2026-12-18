using Game.Gameplay;
using static Game.Gameplay.IceCreamBackupPower;
using Feature = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3109Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void Missing()
        {
            var result = Evaluate(null, -1, -1, null);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Unknown, null, null)));
        }

        [Test]
        public void Empty()
        {
            var result = Evaluate(Feature.None, -1, -1, null);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Incompatible, null, null)));
        }

        [Test]
        public void PalletsOnly()
        {
            var result = Evaluate(Feature.Pallets, -1, -1, null);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Incompatible, null, null)));
        }

        [Test]
        public void CoolingOnly()
        {
            var result = Evaluate(Feature.Refrigeration, -1, -1, null);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Incompatible, null, null)));
        }

        [Test]
        public void ExactBeforePlug()
        {
            var result = Evaluate(Both, 10, 6, new[] { new Stage("a", 60, 63, false, 2), new Stage("b", 63, 65, true, 4) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Success, null, 8L)));
        }

        [Test]
        public void CapThenDrain()
        {
            var result = Evaluate(Both, 10, 9, new[] { new Stage("a", 0, 3, true, 4), new Stage("b", 8, 10, false, 3) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Success, null, 4L)));
        }

        [Test]
        public void PartialMinute()
        {
            var result = Evaluate(Both, 10, 5, new[] { new Stage("a", 60, 63, false, 2) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.NoSolution, 62L, null)));
        }

        [Test]
        public void HugeCharge()
        {
            var result = Evaluate(Both, 10, 0, new[] { new Stage("a", 0, long.MaxValue, true, long.MaxValue) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Success, null, 10L)));
        }

        [Test]
        public void HugeDrain()
        {
            var result = Evaluate(Both, long.MaxValue, long.MaxValue, new[] { new Stage("a", 0, long.MaxValue, false, long.MaxValue) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.NoSolution, 1L, null)));
        }

        [Test]
        public void Idle()
        {
            var result = Evaluate(Both, 10, 5, new[] { new Stage("a", 0, 4, false, 0) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.Success, null, 5L)));
        }

        [Test]
        public void NullPlan()
        {
            var result = Evaluate(Both, 10, 0, null);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void OverCapacity()
        {
            var result = Evaluate(Both, 1, 2, new Stage[0]);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void Negative()
        {
            var result = Evaluate(Both, 10, -1, new Stage[0]);
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void Blank()
        {
            var result = Evaluate(Both, 1, 0, new[] { new Stage(" ", 0, 1, true, 1) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void Reverse()
        {
            var result = Evaluate(Both, 1, 0, new[] { new Stage("a", 2, 1, true, 1) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void Rate()
        {
            var result = Evaluate(Both, 1, 0, new[] { new Stage("a", 0, 1, true, -1) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void OverlapAfterShortage()
        {
            var result = Evaluate(Both, 1, 0, new[] { new Stage("a", 0, 2, false, 1), new Stage("b", 1, 3, true, 1) });
            Assert.That(result, Is.EqualTo(((Outcome, long?, long?))(Outcome.InvalidInput, null, null)));
        }
    }
}
