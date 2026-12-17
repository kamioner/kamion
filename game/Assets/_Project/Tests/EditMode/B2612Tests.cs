using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairyRecall;

namespace Game.Tests.EditMode
{
    public class B2612Tests
    {
        // WORKING_VALUE
        const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        static readonly (string, string)[] Manifest =
        {
            ("p", "A"), ("Z", "A"), ("x", "B"), ("a", "A"), ("P", "A"), ("b", "A")
        };
        static readonly (string, string)[] Deliveries =
        {
            ("a", "s"), ("x", "s"), ("Z", "s"), ("b", "S")
        };

        [Test]
        public void MixedStoreReceivesOnlyRecalledIdsInReport()
        {
            var result = Trace("A", Manifest, Deliveries, Full);
            Assert.AreEqual(Status.Success, result.State);
            CollectionAssert.AreEqual(new[] { "S", "s" }, result.ByStore.Keys);
            CollectionAssert.AreEqual(new[] { "b" }, result.ByStore["S"]);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.ByStore["s"]);
            CollectionAssert.AreEqual(new[] { "P", "p" }, result.OnTruck);
        }

        [Test]
        public void EquipmentGatesTracing()
        {
            CheckEmpty(Status.Unknown, Trace("A", Manifest, Deliveries, null));
            CheckEmpty(Status.Incompatible, Trace("A", Manifest, Deliveries, CargoFit.Feature.Pallets));
        }

        [Test]
        public void AbsentBatchDiffersFromInvalidRecords()
        {
            CheckEmpty(Status.BatchNotFound, Trace("C", Manifest, Deliveries, Full));
            CheckEmpty(Status.InvalidInput, Trace(" ", Manifest, Deliveries, Full));
            CheckEmpty(Status.InvalidInput, Trace("A", null, Deliveries, Full));
            CheckEmpty(Status.InvalidInput, Trace("A", Manifest, null, Full));
            CheckEmpty(Status.InvalidInput, Trace("A", Manifest, new[] { ("?", "s") }, Full));
            CheckEmpty(Status.InvalidInput, Trace("A", Manifest, new[] { ("a", " ") }, Full));
            CheckEmpty(Status.InvalidInput, Trace("A", new[] { ("p", "A"), ("p", "B") },
                System.Array.Empty<(string, string)>(), Full));
        }

        [Test]
        public void DuplicateDeliveryInvalidatesWholeReport()
        {
            CheckEmpty(Status.InvalidInput, Trace("A", Manifest, new[] { ("a", "s"), ("a", "S") }, Full));
            CheckEmpty(Status.InvalidInput, Trace("A", Manifest, new[] { ("x", "s"), ("x", "s") }, Full));
        }

        static void CheckEmpty(Status expected, Result result)
        {
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(0, result.ByStore.Count);
            Assert.AreEqual(0, result.OnTruck.Count);
        }
    }
}
