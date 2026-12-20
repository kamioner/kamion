using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardSlatePallet;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and masses in grams.
    public class B6007Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [Test]
        public void OneExtraGramOfSpacerSplitsAnExactFit()
        {
            var input = new[] { new Slate("Z", 40000), new Slate("A", 49000) };
            var before = Pack(Load, input, 100000, 10000, 1000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, before.Fit);
            Assert.AreEqual(Outcome.Packed, before.Status);
            Assert.AreEqual(1, before.Pallets.Count);
            Assert.AreEqual(100000L, before.Pallets[0].GrossG);
            Assert.AreEqual(2, before.Pallets[0].Slates.Count);

            var after = Pack(Load, input, 100000, 10000, 1001);
            Assert.AreEqual(Outcome.Packed, after.Status);
            Assert.AreEqual(2, after.Pallets.Count);
            Assert.AreEqual(50000L, after.Pallets[0].GrossG);
            Assert.AreEqual(59000L, after.Pallets[1].GrossG);
            Assert.AreEqual("Z", after.Pallets[0].Slates[0].Id);
            Assert.AreEqual("A", after.Pallets[1].Slates[0].Id);
        }

        [Test]
        public void PreservesOrderAndRestartsSpacerCountOnEachPallet()
        {
            var input = new[] { new Slate("z", 3), new Slate("A", 3), new Slate("a", 3),
                new Slate("B", 5), new Slate("C", 4) };
            for (int run = 0; run < 2; run++)
            {
                var result = Pack(Load | CargoFit.Feature.Refrigeration, input, 13, 2, 1);
                Assert.AreEqual(2, result.Pallets.Count);
                Assert.AreEqual(13L, result.Pallets[0].GrossG);
                Assert.AreEqual(12L, result.Pallets[1].GrossG);
                Assert.AreEqual(3, result.Pallets[0].Slates.Count);
                Assert.AreEqual(2, result.Pallets[1].Slates.Count);
                var expected = new[] { "z", "A", "a", "B", "C" };
                for (int i = 0; i < input.Length; i++)
                {
                    Assert.AreEqual(expected[i], input[i].Id);
                    Assert.AreEqual(expected[i], result.Pallets[i / 3].Slates[i % 3].Id);
                }
            }
        }

        [Test]
        public void OverweightLastSlateCancelsWholePlan()
        {
            var result = Pack(Load, new[] { new Slate("A", 9), new Slate("B", 9),
                new Slate("C", 10) }, 10, 1, 0);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0, result.Pallets.Count);
        }

        [Test]
        public void RejectsMalformedDataEvenAfterHeavySlate()
        {
            var a = new Slate("A", 1);
            var input = new[] { a };
            Assert.AreEqual(Outcome.InvalidData, Pack(Load, null, 1, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Load, new Slate[0], 1, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Load, input, 0, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Load, input, 1, -1, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Load, input, 1, 0, -1).Status);
            foreach (var bad in new[] { a, new Slate(" ", 1), new Slate(null, 1),
                new Slate("B", 0), new Slate("B", -1) })
            {
                var result = Pack(Load, new[] { new Slate("A", 2), bad }, 1, 0, 0);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.Pallets.Count);
            }
        }

        [Test]
        public void BlocksBeforeValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Pack(declared, null, 0, -1, -1);
                var expected = declared == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.AreEqual(0, result.Pallets.Count);
            }
        }

        [Test]
        public void ExtremeMassesCannotWrap()
        {
            var input = new[] { new Slate("A", long.MaxValue), new Slate("B", 1) };
            var result = Pack(Load, input, long.MaxValue, 0, long.MaxValue);
            Assert.AreEqual(2, result.Pallets.Count);
            Assert.AreEqual(long.MaxValue, result.Pallets[0].GrossG);
            Assert.AreEqual(1L, result.Pallets[1].GrossG);
            Assert.AreEqual(Outcome.Infeasible, Pack(Load, input, long.MaxValue, 1, 0).Status);
        }
    }
}
