using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using O = Game.Gameplay.BulkScaleTolerance.Outcome;

namespace Game.Tests.EditMode
{
    public class B1810Tests
    {
        // Scenario values are WORKING_VALUE, in whole kilograms.
        const F bulk = F.LooseBulk;
        const int max = int.MaxValue;

        [Test]
        public void DeclarationTakesPriorityOverMeasurements()
        {
            Check(null, -1, 0, 0, 0, O.Unknown);
            Check(F.None, 0, -1, 0, 0, O.Incompatible);
            Check((F)8, 1, 0, 1, 0, O.Unknown);
        }

        [Test]
        public void TouchAndContainmentReturnClosedIntersection()
        {
            Check(bulk, 100, 2, 105, 3, O.Overlap, 102, 102);
            Check(bulk, 100, 8, 101, 2, O.Overlap, 99, 103);
        }

        [Test]
        public void OneKilogramGapRequiresReweighing()
        {
            Check(bulk, 100, 2, 106, 3, O.Reweigh, gap: 1);
        }

        [Test]
        public void BoundsRespectZeroAndCanExceedIntMaxValue()
        {
            Check(bulk | F.Pallets, 1, 3, 2, 4, O.Overlap, 0, 4);
            Check(bulk, 0, 0, 0, 0, O.Overlap, 0, 0);
            Check(bulk, max, max, max, 1, O.Overlap, 2147483646, 2147483648);
        }

        [Test]
        public void NegativeMassOrErrorIsInvalid()
        {
            Check(bulk, -1, 0, 1, 0, O.InvalidInput);
            Check(bulk, 1, -1, 1, 0, O.InvalidInput);
        }

        static void Check(F? declared, int a, int da, int b, int db,
            O outcome, long? min = null, long? max = null, long? gap = null)
        {
            var expected = (outcome, min, max, gap);
            Assert.That(BulkScaleTolerance.Compare(declared, a, da, b, db), Is.EqualTo(expected));
            Assert.That(BulkScaleTolerance.Compare(declared, b, db, a, da), Is.EqualTo(expected));
        }
    }
}
