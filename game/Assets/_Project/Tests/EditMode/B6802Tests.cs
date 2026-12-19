using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryTare;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional types, counts and weights in grams.
    public class B6802Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;
        private static readonly Pallet A = new Pallet("A", "wood", "big", 3, 10000);
        private static readonly Pallet B = new Pallet("a", "light", "small", 2, 6000);

        private static Dictionary<string, long> Carriers() =>
            new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase) { ["wood"] = 2000, ["light"] = 900 };

        private static Dictionary<string, long> Crates() =>
            new Dictionary<string, long> { ["big"] = 500, ["small"] = 100 };

        private static void Check(Result result, Outcome status, long? net = null, long? gross = null,
            params Feature[] missing)
        {
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.Missing, Is.EqualTo(missing));
            Assert.That(result.NetGrams, Is.EqualTo(net));
            Assert.That(result.GrossGrams, Is.EqualTo(gross));
        }

        [Test]
        public void MixedTypesRepeatWithoutMutatingInputs()
        {
            var pallets = new[] { B, A };
            var carriers = Carriers();
            var crates = Crates();
            for (int i = 0; i < 2; i++)
                Check(Calculate(Both, pallets, carriers, crates), Outcome.Success, 11400, 16000);
            Check(Calculate(Both | Feature.LooseBulk, new[] { A, B }, carriers, crates),
                Outcome.Success, 11400, 16000);
            Assert.That(pallets, Is.EqualTo(new[] { B, A }));
            Assert.That(carriers, Is.EqualTo(Carriers()));
            Assert.That(crates, Is.EqualTo(Crates()));
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Check(Calculate(null, null, null, null), Outcome.Unknown);
            Check(Calculate((Feature)128, new[] { A }, Carriers(), Crates()), Outcome.Unknown);
            Check(Calculate(Feature.None, null, null, null), Outcome.Incompatible, null, null,
                Feature.Pallets, Feature.Refrigeration);
        }

        [TestCase(Feature.Pallets, Feature.Refrigeration)]
        [TestCase(Feature.Refrigeration, Feature.Pallets)]
        public void ReportsOneMissingFeature(Feature declared, Feature missing)
        {
            Check(Calculate(declared, new[] { A }, Carriers(), Crates()), Outcome.Incompatible, null, null, missing);
        }

        [TestCase(3500L)]
        [TestCase(3501L)]
        [TestCase(long.MaxValue)]
        public void ExactGramBoundaries(long gross)
        {
            var pallet = new Pallet("p", "wood", "big", 3, gross);
            Check(Calculate(Both, new[] { pallet }, Carriers(), Crates()), Outcome.Success, gross - 3500, gross);
        }

        [TestCase(null, "wood", "big", 3, 4000)]
        [TestCase(" ", "wood", "big", 3, 4000)]
        [TestCase("A", "wood", "big", 3, 4000)]
        [TestCase("p", null, "big", 3, 4000)]
        [TestCase("p", "WOOD", "big", 3, 4000)]
        [TestCase("p", "wood", null, 3, 4000)]
        [TestCase("p", "wood", "unknown", 3, 4000)]
        [TestCase("p", "wood", "big", 0, 4000)]
        [TestCase("p", "wood", "big", -1, 4000)]
        [TestCase("p", "wood", "big", 3, -1)]
        [TestCase("p", "wood", "big", 3, 3499)]
        public void BadSecondPalletDiscardsEntireBatch(string id, string carrier, string crate, int count, int gross)
        {
            var bad = new Pallet(id, carrier, crate, count, gross);
            Check(Calculate(Both, new[] { A, bad }, Carriers(), Crates()), Outcome.InvalidData);
        }

        [Test]
        public void MissingInputsAndBadCatalogs()
        {
            var batch = new[] { A };
            Check(Calculate(Both, null, Carriers(), Crates()), Outcome.InvalidData);
            Check(Calculate(Both, Array.Empty<Pallet>(), Carriers(), Crates()), Outcome.InvalidData);
            Check(Calculate(Both, batch, null, Crates()), Outcome.InvalidData);
            Check(Calculate(Both, batch, Carriers(), null), Outcome.InvalidData);
            var carriers = Carriers();
            carriers["wood"] = -1;
            Check(Calculate(Both, batch, carriers, Crates()), Outcome.InvalidData);
            var crates = Crates();
            crates["big"] = 0;
            Check(Calculate(Both, batch, Carriers(), crates), Outcome.InvalidData);
            carriers = Carriers();
            carriers[" "] = 1;
            Check(Calculate(Both, batch, carriers, Crates()), Outcome.InvalidData);
        }

        [Test]
        public void RejectsOverflowInProductTareAndGrossTotal()
        {
            var crates = Crates();
            crates["big"] = long.MaxValue / 2 + 1;
            var max = new Pallet("p", "wood", "big", 2, long.MaxValue);
            Check(Calculate(Both, new[] { max }, Carriers(), crates), Outcome.InvalidData);
            var carriers = Carriers();
            carriers["wood"] = long.MaxValue;
            Check(Calculate(Both, new[] { max }, carriers, Crates()), Outcome.InvalidData);
            var empty = new Pallet("e", "wood", "big", 1, 2500);
            Check(Calculate(Both, new[] { max, empty }, Carriers(), Crates()), Outcome.InvalidData);
        }
    }
}
