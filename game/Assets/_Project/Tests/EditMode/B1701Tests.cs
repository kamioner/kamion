using System;
using System.Linq;
using NUnit.Framework;
using static Game.Gameplay.ChillBandIntersection;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE, temperatury w 0,1 °C
    public class B1701Tests
    {
        const F Cold = F.Refrigeration;

        [TestCase(20, 40, Status.Compatible)]
        [TestCase(21, 40, Status.Conflict)]
        [TestCase(40, 21, Status.InvalidInput)]
        public void EquipmentPrecedesBandCheck(int min, int max, Status expected)
        {
            Batch[] input = { new Batch("A", -10, 20), new Batch("B", min, max) };
            Verify(null, input, Status.Unknown);
            Verify(F.None, input, Status.Incompatible);
            Verify(Cold, input, expected, expected == Status.Compatible ? (20, 20) : null,
                expected == Status.Conflict ? "B" : "", expected == Status.Conflict ? "A" : "");
        }

        [Test]
        public void ConflictIncludesEveryTieInOrdinalOrder()
        {
            Batch[] ties =
            {
                new Batch("z", 21, 30), new Batch("d", 0, 10), new Batch("A", 21, 40),
                new Batch("C", -5, 10), new Batch("x", 0, 30)
            };
            Verify(Cold, ties, Status.Conflict, null, "A,z", "C,d");
            Verify(Cold, ties.Reverse().ToArray(), Status.Conflict, null, "A,z", "C,d");
        }

        [Test]
        public void ExtremeBoundsAndNegativeIntersection()
        {
            Verify(Cold | F.Pallets, new[] { new Batch("a", int.MinValue, int.MaxValue),
                new Batch("b", -50, -1) }, Status.Compatible, (-50, -1));
            Verify(Cold, new[] { new Batch("a", int.MinValue, int.MinValue),
                new Batch("b", int.MaxValue, int.MaxValue) }, Status.Conflict, null, "b", "a");
        }

        [Test]
        public void MissingOrAmbiguousInput()
        {
            Verify(Cold, null, Status.InvalidInput);
            Verify(Cold, Array.Empty<Batch>(), Status.InvalidInput);
            Verify(Cold, new[] { new Batch(" ", 0, 1) }, Status.InvalidInput);
            Verify(Cold, new[] { new Batch("a", 0, 1), new Batch("a", 2, 3) }, Status.InvalidInput);
            Verify((F)128, null, Status.Unknown);
        }

        static void Verify(F? declared, Batch[] input, Status expected, (int, int)? band = null,
            string lower = "", string upper = "")
        {
            var copy = input?.ToArray();
            var result = Check(declared, input);
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(band, result.CommonBand);
            Assert.AreEqual(lower, string.Join(",", result.HighestMinIds));
            Assert.AreEqual(upper, string.Join(",", result.LowestMaxIds));
            Assert.AreEqual(copy, input);
        }
    }
}
