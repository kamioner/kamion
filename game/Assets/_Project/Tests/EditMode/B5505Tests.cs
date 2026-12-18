using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GlassArtPayload;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario masses and limits in grams.
    public class B5505Tests
    {
        private static Crate Box(string id, params string[] panes)
            => new Crate(id, "P", 5, panes);

        [Test]
        public void GatePrecedesValidation()
        {
            foreach (var feature in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var response = Check(feature, -1, null, null, null);
                Assert.AreEqual(feature == null || feature == (Feature)8
                    ? Verdict.Unknown : Verdict.Incompatible, response.Status);
                Assert.IsNull(response.Payload);
            }
        }

        [Test]
        public void SharedPalletAndExactLimits()
        {
            var response = Check(Feature.Pallets | Feature.Refrigeration, 80,
                new[] { new Pallet("P", 10, 70), new Pallet("empty", 10, 10) },
                new[] { Box("a", "x", "y"), Box("b", "X") },
                new[] { new Pane("x", 20), new Pane("y", 20), new Pane("X", 10), new Pane("unused", 90) });
            Assert.AreEqual(Verdict.Compatible, response.Status);
            Assert.AreEqual(80L, response.Payload.TotalG);
            Assert.AreEqual(0L, response.Payload.MarginG);
            Assert.AreEqual(0, response.Payload.Overloads.Count);
            Assert.IsTrue(response.Payload.Fits);
        }

        [Test]
        public void VehicleHasRoomButPalletsFailRepeatably()
        {
            var pallets = new[] { new Pallet("a", 10, 30), new Pallet("Z", 5, 15) };
            var crates = new[] { new Crate("c", "a", 5, new[] { "x" }),
                                 new Crate("d", "Z", 2, new[] { "y" }) };
            var panes = new[] { new Pane("x", 20), new Pane("y", 10) };
            for (int i = 0; i < 2; i++)
            {
                var result = Check(Feature.Pallets, 60, pallets, crates, panes).Payload;
                Assert.AreEqual(52L, result.TotalG);
                Assert.AreEqual(8L, result.MarginG);
                Assert.IsFalse(result.Fits);
                Assert.AreEqual(2, result.Overloads.Count);
                Assert.AreEqual(("Z", 2L), result.Overloads[0]);
                Assert.AreEqual(("a", 5L), result.Overloads[1]);
                Assert.AreEqual("a", pallets[0].Id);
                Assert.AreEqual("x", crates[0].PaneIds[0]);
            }
        }

        [Test]
        public void VehicleOnlyOverload()
        {
            var result = Check(Feature.Pallets, 19, new[] { new Pallet("P", 5, 25) },
                new[] { Box("c", "x") }, new[] { new Pane("x", 10) }).Payload;
            Assert.AreEqual(-1L, result.MarginG);
            Assert.AreEqual(0, result.Overloads.Count);
            Assert.IsFalse(result.Fits);
        }

        private static void Invalid(Crate[] crates, Pallet[] pallets = null, Pane[] panes = null,
            long capacity = 100)
        {
            var response = Check(Feature.Pallets, capacity,
                pallets ?? new[] { new Pallet("P", 10, 50) }, crates, panes ?? new[] { new Pane("x", 5) });
            Assert.AreEqual(Verdict.Compatible, response.Status);
            Assert.IsNull(response.Payload);
        }

        [Test]
        public void PaneCannotTravelTwice()
        {
            Invalid(new[] { Box("a", "x", "x") });
            Invalid(new[] { Box("a", "x"), new Crate("b", "Q", 5, new[] { "x" }) },
                new[] { new Pallet("P", 10, 50), new Pallet("Q", 10, 50) });
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            var empty = new Crate[0];
            Invalid(null);
            Invalid(new[] { Box("a"), Box("a") });
            Invalid(empty, new[] { new Pallet("P", 1, 5), new Pallet("P", 2, 6) });
            Invalid(empty, panes: new[] { new Pane("x", 1), new Pane("x", 2) });
            Invalid(new[] { Box("") });
            Invalid(empty, new[] { new Pallet(" ", 1, 5) });
            Invalid(empty, panes: new[] { new Pane(null, 1) });
            Invalid(new[] { Box("a", "missing") });
            Invalid(new[] { Box("a", null) });
            Invalid(new[] { new Crate("a", "missing", 1, new string[0]) });
        }

        [Test]
        public void InvalidMassAndOverflow()
        {
            var empty = new Crate[0];
            Invalid(empty, capacity: -1);
            Invalid(empty, new[] { new Pallet("P", -1, 10) });
            Invalid(empty, new[] { new Pallet("P", 1, -1) });
            Invalid(new[] { new Crate("a", "P", -1, new string[0]) });
            Invalid(empty, panes: new[] { new Pane("x", 0) });
            Invalid(new[] { Box("a", "x") }, panes: new[] { new Pane("x", long.MaxValue) });
            Invalid(empty, new[] { new Pallet("P", long.MaxValue, long.MaxValue), new Pallet("Q", 1, 1) });
        }
    }
}
