using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Share = Game.Gameplay.PotatoSupplierShare;
using Supplier = Game.Gameplay.PotatoSupplierShare.Supplier;
using Status = Game.Gameplay.PotatoSupplierShare.Status;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic accepted masses and payments in PLN grosze.
    public sealed class B3913Tests
    {
        [TestCase(10L, 1L, 2L, 3L, 2L, 3L, 5L)]
        [TestCase(11L, 1L, 2L, 3L, 2L, 4L, 5L)]
        [TestCase(2L, 1L, 1L, 1L, 1L, 1L, 0L)]
        [TestCase(1L, 0L, 1L, 1L, 0L, 1L, 0L)]
        [TestCase(0L, 2L, 1L, 0L, 0L, 0L, 0L)]
        [TestCase(long.MaxValue, long.MaxValue, long.MaxValue, 0L,
            long.MaxValue / 2 + 1, long.MaxValue / 2, 0L)]
        public void AllocatesExactlyInOrdinalOrder(long amount, long first, long second,
            long third, long expectedA, long expectedZ, long expectedLowerA)
        {
            var input = new[] { new Supplier("a", third), new Supplier("Z", second), new Supplier("A", first) };
            var before = (Supplier[])input.Clone();
            var result = Share.Allocate(Feature.Pallets | Feature.Refrigeration, amount, input);
            Assert.AreEqual(Status.Allocated, result.Status);
            CollectionAssert.AreEqual(before, input);
            Assert.AreEqual(3, result.Payments.Count);
            var ids = new[] { "A", "Z", "a" };
            var expected = new[] { expectedA, expectedZ, expectedLowerA };
            long sum = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreEqual(ids[i], result.Payments[i].Id);
                Assert.AreEqual(expected[i], result.Payments[i].Grosze);
                sum = checked(sum + result.Payments[i].Grosze);
            }
            Assert.AreEqual(amount, sum);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((Feature)8, Status.Unknown)]
        [TestCase(Feature.None, Status.Incompatible)]
        [TestCase(Feature.LooseBulk, Status.Incompatible)]
        [TestCase(Feature.Pallets, Status.InvalidData)]
        public void ChecksTrailerFirst(Feature? declared, Status expected)
        {
            var result = Share.Allocate(declared, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsEmpty(result.Payments);
        }

        [Test]
        public void MissingListIsInvalid()
        {
            CheckEmpty(Status.InvalidData, 1, null);
        }

        [Test]
        public void EmptyListHasNoBasis()
        {
            CheckEmpty(Status.NoBasis, 1, new Supplier[0]);
        }

        [Test]
        public void ZeroMassHasNoBasis()
        {
            CheckEmpty(Status.NoBasis, 1, new Supplier("A", 0), new Supplier("B", 0));
        }

        [TestCase(null, 1L, 1L)]
        [TestCase("", 1L, 1L)]
        [TestCase(" ", 1L, 1L)]
        [TestCase("A", 1L, 1L)]
        [TestCase("B", -1L, 1L)]
        [TestCase("B", 1L, -1L)]
        public void RejectsInvalidData(string id, long kg, long amount)
        {
            CheckEmpty(Status.InvalidData, amount, new Supplier("A", 1), new Supplier(id, kg));
        }

        static void CheckEmpty(Status expected, long amount, params Supplier[] input)
        {
            var result = Share.Allocate(Feature.Pallets, amount, input);
            Assert.AreEqual(expected, result.Status);
            Assert.IsEmpty(result.Payments);
        }
    }
}
