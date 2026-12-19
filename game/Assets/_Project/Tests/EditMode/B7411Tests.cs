using System;
using Game.Gameplay;
using NUnit.Framework;
using Volume = Game.Gameplay.BookRelayRecall.Volume;
using static Game.Gameplay.BookRelayRecall;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic library index and recall IDs.
    public class B7411Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TwoHitsHoldOneCrateAndExcludeUnaffectedCrates()
        {
            var rows = new[] {
                new Volume("1", "X", "b"), new Volume("2", "T", "A"),
                new Volume("3", "U", "b"), new Volume("4", "T", "b"),
                new Volume("5", "t", "C"), new Volume("6", "Y", "A"),
                new Volume("7", "Z", "A")
            };
            var titles = new[] { "U", "T" };
            var original = (Volume[])rows.Clone();
            for (int i = 0; i < 2; i++)
            {
                var response = Evaluate(Pallets | CargoFit.Feature.Refrigeration, rows, titles);
                Assert.AreEqual(CargoFit.Verdict.Compatible, response.Status);
                var crates = response.Result.Crates;
                Assert.AreEqual(2, crates.Count);
                Assert.AreEqual("A", crates[0].CrateId);
                Assert.AreEqual(1, crates[0].Recalled);
                Assert.AreEqual(2, crates[0].Remaining);
                Assert.AreEqual("b", crates[1].CrateId);
                Assert.AreEqual(2, crates[1].Recalled);
                Assert.AreEqual(1, crates[1].Remaining);
                Assert.AreEqual(3, response.Result.TotalRemaining);
                CollectionAssert.AreEqual(original, rows);
                CollectionAssert.AreEqual(new[] { "U", "T" }, titles);
            }
        }

        [Test]
        public void AllCopiesOfOneTitleAreRecalled()
        {
            var rows = new[] { new Volume("v", "T", "A"), new Volume("V", "T", "A") };
            var result = Evaluate(Pallets, rows, new[] { "T" }).Result;
            Assert.AreEqual(1, result.Crates.Count);
            Assert.AreEqual(2, result.Crates[0].Recalled);
            Assert.AreEqual(0, result.Crates[0].Remaining);
            Assert.AreEqual(0, result.TotalRemaining);
        }

        [Test]
        public void NoHitsAndEmptyListsAreSuccessful()
        {
            var rows = new[] { new Volume("v", "t", "A") };
            var response = Evaluate(Pallets, rows, new[] { "T" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, response.Status);
            Assert.AreEqual(0, response.Result.Crates.Count);
            Assert.AreEqual(0, response.Result.TotalRemaining);
            Assert.AreEqual(0, Evaluate(Pallets, rows, Array.Empty<string>()).Result.Crates.Count);
            Assert.AreEqual(0, Evaluate(Pallets, Array.Empty<Volume>(), new[] { "T" }).Result.Crates.Count);
        }

        [Test]
        public void CargoVerdictPrecedesIndexAccess()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var response = Evaluate(declared, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, response.Status);
                Assert.IsNull(response.Result);
            }
            foreach (var declared in new[] { CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var response = Evaluate(declared, null, null);
                Assert.AreEqual(CargoFit.Verdict.Incompatible, response.Status);
                Assert.IsNull(response.Result);
            }
        }

        [Test]
        public void RejectsMissingListsAndDuplicateDefinitions()
        {
            var rows = new[] { new Volume("v", "T", "A"), new Volume("v", "U", "B") };
            var titles = new[] { "T" };
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, titles));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, rows, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, rows, titles));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Array.Empty<Volume>(), new[] { "T", "T" }));
        }

        [Test]
        public void RejectsInvalidIdsEvenWithoutHits()
        {
            foreach (string id in new[] { null, "", " ", " T", "T ", "T\0X" })
            {
                var titles = Array.Empty<string>();
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Array.Empty<Volume>(), new[] { id }));
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Volume(id, "T", "A") }, titles));
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Volume("v", id, "A") }, titles));
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Volume("v", "T", id) }, titles));
            }
        }
    }
}
