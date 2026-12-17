using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using Scan = Game.Gameplay.PickupLabels.Scan;
using S = Game.Gameplay.PickupLabels.Status;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B2314Tests
    {
        [Test]
        public void MaskedMissing()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "B", "A" },
                new Scan[] { new Scan("S", "A"), new Scan("S", "A"), new Scan("T", "B") });
            Assert.AreEqual(S.Compared, result.State);
            CollectionAssert.AreEqual(new string[] { "B" }, result.Missing);
            CollectionAssert.AreEqual(new string[] { }, result.Unexpected);
            CollectionAssert.AreEqual(new string[] { "A" }, result.Repeated);
        }

        [Test]
        public void Complete()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "B", "A" },
                new Scan[] { new Scan("S", "A"), new Scan("T", "A"), new Scan("S", "B") });
            Assert.AreEqual(S.Compared, result.State);
            CollectionAssert.AreEqual(new string[] { }, result.Missing);
            CollectionAssert.AreEqual(new string[] { }, result.Unexpected);
            CollectionAssert.AreEqual(new string[] { }, result.Repeated);
        }

        [Test]
        public void Ordinal()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "a", "Z" },
                new Scan[] { new Scan("S", "x"), new Scan("S", "X"), new Scan("S", "x"), new Scan("S", "X"), new Scan("S", "X") });
            Assert.AreEqual(S.Compared, result.State);
            CollectionAssert.AreEqual(new string[] { "Z", "a" }, result.Missing);
            CollectionAssert.AreEqual(new string[] { "X", "x" }, result.Unexpected);
            CollectionAssert.AreEqual(new string[] { "X", "x" }, result.Repeated);
        }

        [Test]
        public void Empty()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { },
                new Scan[] { });
            Assert.AreEqual(S.Compared, result.State);
            CollectionAssert.AreEqual(new string[] { }, result.Missing);
            CollectionAssert.AreEqual(new string[] { }, result.Unexpected);
            CollectionAssert.AreEqual(new string[] { }, result.Repeated);
        }

        [Test]
        public void ZeroScans()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "A" },
                new Scan[] { });
            Assert.AreEqual(S.Compared, result.State);
            CollectionAssert.AreEqual(new string[] { "A" }, result.Missing);
            CollectionAssert.AreEqual(new string[] { }, result.Unexpected);
            CollectionAssert.AreEqual(new string[] { }, result.Repeated);
        }

        [Test]
        public void NoScans()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "A" },
                null);
            Assert.AreEqual(S.Unknown, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }

        [Test]
        public void NoPlan()
        {
            var result = PickupLabels.Check(F.Pallets, "S", null,
                new Scan[] { });
            Assert.AreEqual(S.Unknown, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }

        [Test]
        public void DuplicatePlan()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "A", "A" },
                new Scan[] { });
            Assert.AreEqual(S.Invalid, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }

        [Test]
        public void BlankLabel()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "A" },
                new Scan[] { new Scan("S", " ") });
            Assert.AreEqual(S.Invalid, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }

        [Test]
        public void BlankStop()
        {
            var result = PickupLabels.Check(F.Pallets, "S", new string[] { "A" },
                new Scan[] { new Scan("", "A") });
            Assert.AreEqual(S.Invalid, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }

        [Test]
        public void NoDeclaration()
        {
            var result = PickupLabels.Check(null, "S", new string[] { "A" },
                new Scan[] { new Scan("S", "A") });
            Assert.AreEqual(S.Unknown, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }

        [Test]
        public void NoEquipment()
        {
            var result = PickupLabels.Check(F.None, "S", new string[] { "A" },
                new Scan[] { new Scan("S", "A") });
            Assert.AreEqual(S.Incompatible, result.State);
            Assert.IsNull(result.Missing);
            Assert.IsNull(result.Unexpected);
            Assert.IsNull(result.Repeated);
        }
    }
}
