using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetBaskets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions and IDs.
    public class B7303Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SmallestFreeAreaWinsWithQuarterTurn()
        {
            var bases = new[]
            {
                new Platform("A", 110, 300, false),
                new Platform("B", 110, 210, true),
                new Platform("C", 220, 110, false),
                new Platform("D", 109, 211, false)
            };
            var result = Select(Pallets | CargoFit.Feature.LooseBulk, 100, 200, 5, bases);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Selection.Value.Status);
            Assert.AreEqual("C", result.Selection.Value.PlatformId);
            Assert.AreEqual(true, result.Selection.Value.Rotated);
        }

        [Test]
        public void ExactFitAndOneMillimetreShortOnEitherAxis()
        {
            var bases = new[] { new Platform("P", 110, 210, false) };
            Assert.AreEqual(Outcome.Selected, Select(Pallets, 100, 200, 5, bases).Selection.Value.Status);
            Assert.AreEqual(Outcome.NoSpace, Select(Pallets, 101, 200, 5, bases).Selection.Value.Status);
            Assert.AreEqual(Outcome.NoSpace, Select(Pallets, 100, 201, 5, bases).Selection.Value.Status);
            Assert.AreEqual(Outcome.Selected, Select(Pallets, 110, 210, 0, bases).Selection.Value.Status);
            Assert.AreEqual(Outcome.NoSpace, Select(Pallets, 110, 210, 1, bases).Selection.Value.Status);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReordering()
        {
            var a = new Platform("a", 100, 400, false);
            var z = new Platform("Z", 200, 200, false);
            var bases = new[] { a, z };
            var first = Select(Pallets, 100, 150, 0, bases).Selection.Value;
            Assert.AreEqual("Z", first.PlatformId);
            Assert.AreEqual(false, first.Rotated);
            Assert.AreEqual(first, Select(Pallets, 100, 150, 0, bases).Selection.Value);
            Assert.AreEqual(first, Select(Pallets, 100, 150, 0, new[] { z, a }).Selection.Value);
            Assert.AreEqual(a, bases[0]);
            Assert.AreEqual(z, bases[1]);
        }

        [Test]
        public void EmptyAndOccupiedAreValidButUnavailable()
        {
            Assert.AreEqual(Outcome.NoSpace, Select(Pallets, 1, 1, 0, Array.Empty<Platform>()).Selection.Value.Status);
            var busy = new[] { new Platform("P", 1, 1, true) };
            var result = Select(Pallets, 1, 1, 0, busy).Selection.Value;
            Assert.AreEqual(Outcome.NoSpace, result.Status);
            Assert.AreEqual(null, result.PlatformId);
        }

        [Test]
        public void InvalidRequest()
        {
            var bases = Array.Empty<Platform>();
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, 1, 0, null).Selection.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, 0, bases).Selection.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, -1, 0, bases).Selection.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, 1, -1, bases).Selection.Value.Status);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterExactFit()
        {
            var good = new Platform("P", 1, 1, false);
            foreach (var bad in new[]
            {
                default(Platform), new Platform(" ", 1, 1, false), new Platform(" P", 1, 1, false),
                new Platform("P", 2, 2, true), new Platform("B", 0, 1, true),
                new Platform("C", 1, -1, false)
            })
            {
                var result = Select(Pallets, 1, 1, 0, new[] { good, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Selection.Value.Status);
            }
        }

        [Test]
        public void CargoGateSuppressesSelection()
        {
            var bases = new[] { new Platform("P", 1, 1, false) };
            var unknown = Select(null, 1, 1, 0, bases);
            var flags = Select((CargoFit.Feature)8, 1, 1, 0, bases);
            var missing = Select(CargoFit.Feature.None, 1, 1, 0, bases);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(false, unknown.Selection.HasValue);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Verdict);
            Assert.AreEqual(false, flags.Selection.HasValue);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.AreEqual(false, missing.Selection.HasValue);
        }

        [Test]
        public void AreaAndPaddingDoNotWrap()
        {
            const int max = int.MaxValue;
            var bases = new[] { new Platform("A", max, max, false), new Platform("B", 2, 2, false) };
            Assert.AreEqual("B", Select(Pallets, 2, 2, 0, bases).Selection.Value.PlatformId);
            Assert.AreEqual("A", Select(Pallets, max, max, 0, bases).Selection.Value.PlatformId);
            Assert.AreEqual(Outcome.NoSpace, Select(Pallets, max, max, max, bases).Selection.Value.Status);
        }
    }
}
