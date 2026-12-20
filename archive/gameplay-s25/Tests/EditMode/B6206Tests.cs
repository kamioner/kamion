using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoAccess;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes and pallet layouts.
    public sealed class B6206Tests
    {
        const CargoFit.Feature Both = Pallets | Refrigeration;

        [Test]
        public void GatePrecedesInputValidation()
        {
            foreach (var declaration in new CargoFit.Feature?[]
                     { null, (CargoFit.Feature)8, None, Pallets, Refrigeration })
            {
                var result = Check(null, null, declaration);
                var unknown = declaration == null || declaration == (CargoFit.Feature)8;
                Assert.AreEqual(unknown ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, result.Fit);
                Assert.AreEqual(Outcome.NotChecked, result.Status);
                Assert.IsNull(result.StopIndex);
                Assert.IsEmpty(result.BlockersByRow);
            }
        }

        [Test]
        public void IndependentRowsAndSameStoreAreClear()
        {
            var result = Check(new[]
            {
                new[] { new Pallet("x", "A"), new Pallet("X", "A"), new Pallet("y", "a") },
                new[] { new Pallet("z", "a") }
            }, new[] { "A", "a" }, Both);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Clear, result.Status);
            Assert.IsNull(result.StopIndex);
            Assert.IsNull(result.StoreId);
            Assert.IsEmpty(result.BlockersByRow);
        }

        [Test]
        public void EmptyRouteAndLoadAreClear()
        {
            Assert.AreEqual(Outcome.Clear, Check(Array.Empty<Pallet[]>(), Array.Empty<string>(), Both).Status);
        }

        [Test]
        public void EarliestStopWinsEvenInLastRow()
        {
            var result = Check(new[]
            {
                new[] { new Pallet("c", "C"), new Pallet("b", "B") },
                new[] { new Pallet("d", "C"), new Pallet("a", "A") }
            }, new[] { "A", "B", "C" }, Both);
            Assert.AreEqual(Outcome.RequiresMove, result.Status);
            Assert.AreEqual(0, result.StopIndex);
            Assert.AreEqual("A", result.StoreId);
            Assert.IsEmpty(result.BlockersByRow[0]);
            CollectionAssert.AreEqual(new[] { "d" }, result.BlockersByRow[1]);
        }

        [Test]
        public void EachObstacleOnceBeforeDeepestTargetAndAfterPreviousDeliveries()
        {
            var rows = new[]
            {
                new[] { new Pallet("done", "A"), new Pallet("a", "C"), new Pallet("b1", "B"),
                        new Pallet("Z", "D"), new Pallet("b2", "B"), new Pallet("tail", "C") },
                Array.Empty<Pallet>(),
                new[] { new Pallet("c", "C"), new Pallet("b3", "B") }
            };
            var stores = new[] { "A", "B", "C", "D" };
            var original = Array.ConvertAll(rows, row => (Pallet[])row.Clone());
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Check(rows, stores, Both);
                Assert.AreEqual(Outcome.RequiresMove, result.Status);
                Assert.AreEqual(1, result.StopIndex);
                Assert.AreEqual("B", result.StoreId);
                Assert.AreEqual(3, result.BlockersByRow.Count);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, result.BlockersByRow[0]);
                Assert.IsEmpty(result.BlockersByRow[1]);
                CollectionAssert.AreEqual(new[] { "c" }, result.BlockersByRow[2]);
                CollectionAssert.AreEqual(original, rows);
                CollectionAssert.AreEqual(new[] { "A", "B", "C", "D" }, stores);
            }
        }

        [Test]
        public void RejectsMalformedManifestEvenAfterFindingBlockage()
        {
            var stores = new[] { "A", "B" };
            var blocked = new[] { new Pallet("x", "B"), new Pallet("y", "A") };
            void Invalid(Pallet[][] rows, string[] route)
            {
                var result = Check(rows, route, Both);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.StopIndex);
                Assert.IsEmpty(result.BlockersByRow);
            }
            Invalid(null, stores);
            Invalid(new[] { blocked }, null);
            Invalid(new[] { blocked, null }, stores);
            Invalid(new[] { blocked }, new[] { "A", "B", "A" });
            Invalid(new[] { blocked }, new[] { "A", "B", " " });
            Invalid(new[] { blocked, new[] { new Pallet("x", "A") } }, stores);
            Invalid(new[] { new[] { new Pallet(" ", "A") } }, stores);
            Invalid(new[] { new[] { new Pallet("x", null) } }, stores);
            Invalid(new[] { new[] { new Pallet("x", "C") } }, stores);
            Invalid(new[] { new[] { default(Pallet) } }, stores);
        }
    }
}
