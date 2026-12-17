using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DockTransferFallback;

namespace Game.Tests.EditMode
{
    public class B2110Tests
    {
        // WORKING_VALUE: synthetic timetable and pallet counts.
        const CargoFit.Feature P = CargoFit.Feature.Pallets;
        static readonly Trip slow = new Trip("S", "D", 10, 30, 2);
        static readonly Trip fast = new Trip("F", "D", 15, 20, 2);
        static readonly Trip lower = new Trip("a", "D", 10, 20, 2);
        static readonly Trip upper = new Trip("Z", "D", 10, 20, 2);
        static readonly Trip[] rejected =
        {
            new Trip("C", "D", 10, 11, 2, true),
            new Trip("T", "d", 10, 11, 2),
            new Trip("L", "D", 10, 11, 1),
            new Trip("E", "D", 9, 11, 2)
        };

        [Test]
        public void LaterFaster()
        {
            var result = Select(P, "D", 2, 10, 25, new[] { slow, fast });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("F", result.Replacement.Value.Id);
            Assert.AreEqual(-5, result.DeltaMinutes.Value);
        }

        [Test]
        public void DepartureThenOrdinal()
        {
            var result = Select(P, "D", 2, 10, 20, new[] { fast, lower, upper });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("Z", result.Replacement.Value.Id);
            Assert.AreEqual(0, result.DeltaMinutes.Value);
        }

        [Test]
        public void ReverseOrder()
        {
            var result = Select(P, "D", 2, 10, 20, new[] { upper, lower, fast });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("Z", result.Replacement.Value.Id);
            Assert.AreEqual(0, result.DeltaMinutes.Value);
        }

        [Test]
        public void Filtered()
        {
            var result = Select(P, "D", 2, 10, 25, rejected);
            Assert.AreEqual(Outcome.NoReplacement, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Select(null, "D", 2, 10, 25, null);
            Assert.AreEqual(Outcome.Unknown, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = Select(CargoFit.Feature.None, "D", 2, 10, 25, new[] { fast });
            Assert.AreEqual(Outcome.Incompatible, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void NullSchedule()
        {
            var result = Select(P, "D", 2, 10, 25, null);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void Duplicate()
        {
            var result = Select(P, "D", 2, 10, 25, new[] { fast, fast });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void EmptyInterval()
        {
            var result = Select(P, "D", 2, 10, 25, new[] { fast, new Trip("X", "D", 12, 12, 2) });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void NegativePlan()
        {
            var result = Select(P, "D", 2, 10, long.MinValue, new[] { fast });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void ZeroLoad()
        {
            var result = Select(P, "D", 0, 10, 25, new[] { fast });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Replacement);
            Assert.IsNull(result.DeltaMinutes);
        }

        [Test]
        public void ExtremeDelay()
        {
            var result = Select(P, "D", 2, 10, 0, new[] { new Trip("X", "D", 10, long.MaxValue, 2) });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("X", result.Replacement.Value.Id);
            Assert.AreEqual(long.MaxValue, result.DeltaMinutes.Value);
        }

        [Test]
        public void ExtremeAdvance()
        {
            var result = Select(P, "D", 2, 10, long.MaxValue, new[] { fast });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("F", result.Replacement.Value.Id);
            Assert.AreEqual(20 - long.MaxValue, result.DeltaMinutes.Value);
        }
    }
}
