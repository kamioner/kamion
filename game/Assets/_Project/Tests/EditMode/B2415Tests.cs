using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.RailRoadDelta;

// WORKING_VALUE
namespace Game.Tests.EditMode
{
    public class B2415Tests
    {
        [Test]
        public void ChecksDeclarationAndPreservesSignedSavings()
        {
            Check(null, Verdict.Unknown, Status.Unknown);
            Check(Feature.None, Verdict.Incompatible, Status.Incompatible);
            Check(Feature.Pallets, Verdict.Compatible, Status.Calculated, 100000, 18000, 82000);
            Check(Feature.Pallets, Verdict.Compatible, Status.Calculated, 15000, 18000, -3000);
            Check(Feature.Pallets, Verdict.Compatible, Status.Calculated, 18000, 18000, 0);
            Check(Feature.Pallets, Verdict.Compatible, Status.InvalidDistance, 0);
            Check(Feature.Pallets, Verdict.Compatible, Status.MissingData, null);
            Check(Feature.Pallets, Verdict.Compatible, Status.NoSolution, available: false);
            Check(Feature.Pallets, Verdict.Compatible, Status.MissingData, available: null);
        }

        [Test]
        public void ValidatesEveryTripAndChecksBothSums()
        {
            Verify(Calculate(Feature.Pallets, true, 100000, 6000, null, 7000), Status.MissingData);
            Verify(Calculate(Feature.Pallets, true, 100000, 6000, new long[0], 7000), Status.Calculated, 13000, 87000);
            Verify(Calculate(Feature.Pallets, true, 100000, 6000, new long[] { 2000, -1 }, 7000), Status.InvalidDistance);
            Verify(Calculate(Feature.Pallets, true, 100000, 6000, new long[] { long.MaxValue }, 7000), Status.Overflow);
            Verify(Calculate(Feature.Pallets, true, 100000, long.MaxValue, new long[0], 1), Status.Overflow);
        }

        static void Check(Feature? declared, Verdict verdict, Status expected, long? road = 100000,
            long? tractor = null, long? saved = null, bool? available = true)
        {
            var before = CargoFit.Check(Feature.Pallets, declared).Status;
            Assert.That(before, Is.EqualTo(verdict));
            Verify(Calculate(declared, available, road, 6000, new long[] { 2000, 3000 }, 7000),
                expected, tractor, saved);
        }

        static void Verify(Result result, Status expected, long? tractor = null, long? saved = null)
        {
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.TractorMeters, Is.EqualTo(tractor));
            Assert.That(result.SavedMeters, Is.EqualTo(saved));
        }
    }
}
