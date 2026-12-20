using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightWaitFee;

namespace Game.Tests
{
    // WORKING_VALUE: sample simulation minutes and PLN grosze.
    public class B4313Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UnionChargesOnceAndPreservesEvents()
        {
            var waits = new[]
            {
                new Wait("z", 40, 45, true), new Wait("b", 10, 25, true),
                new Wait("a", 10, 12, true), new Wait("c", 20, 30, true),
                new Wait("c", 20, 30, true), new Wait("d", 30, 40, false),
                new Wait("e", 45, 46, true)
            };
            var before = (Wait[])waits.Clone();
            var r = Calculate(Pallets | CargoFit.Feature.Refrigeration, "v", waits, 10, 15, 250);
            Assert.That(r.State, Is.EqualTo(Status.Calculated));
            Assert.That(r.ApprovedMinutes, Is.EqualTo(26));
            Assert.That(r.BillableMinutes, Is.EqualTo(16));
            Assert.That(r.Blocks, Is.EqualTo(2));
            Assert.That(r.FeeGrosze, Is.EqualTo(500));
            Assert.That(waits, Is.EqualTo(before));
        }

        [TestCase(9, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(25, 1)]
        [TestCase(26, 2)]
        public void StartedBlocks(int minutes, int expected)
        {
            var r = Calculate(Pallets, "v", new[] { new Wait("a", 0, minutes, true) }, 10, 15, 250);
            Assert.That(r.State, Is.EqualTo(Status.Calculated));
            Assert.That(r.Blocks, Is.EqualTo(expected));
            Assert.That(r.FeeGrosze, Is.EqualTo(expected * 250));
        }

        [Test]
        public void NoWaitingIsValid()
        {
            var r = Calculate(Pallets, "v", new Wait[0], 0, 1, 1);
            Assert.That(r.State, Is.EqualTo(Status.Calculated));
            Assert.That(r.FeeGrosze, Is.Zero);
        }

        [Test]
        public void CargoFirst()
        {
            Assert.That(Calculate(null, null, null, 0, 0, 0).State, Is.EqualTo(Status.Unknown));
            Assert.That(Calculate((CargoFit.Feature)8, null, null, 0, 0, 0).State, Is.EqualTo(Status.Unknown));
            Assert.That(Calculate(CargoFit.Feature.None, null, null, 0, 0, 0).State,
                Is.EqualTo(Status.Incompatible));
        }

        [TestCase(" ", "a", 0, 1, 0, 1, 1)]
        [TestCase("v", "", 0, 1, 0, 1, 1)]
        [TestCase("v", "a", -1, 1, 0, 1, 1)]
        [TestCase("v", "a", 1, 1, 0, 1, 1)]
        [TestCase("v", "a", 2, 1, 0, 1, 1)]
        [TestCase("v", "a", 0, 1, -1, 1, 1)]
        [TestCase("v", "a", 0, 1, 0, 0, 1)]
        [TestCase("v", "a", 0, 1, 0, 1, -1)]
        public void InvalidInput(string visit, string id, int from, int to, int free, int block, int price)
        {
            var r = Calculate(Pallets, visit, new[] { new Wait(id, from, to, false) }, free, block, price);
            Assert.That(r.State, Is.EqualTo(Status.InvalidData));
        }

        [Test]
        public void Limits()
        {
            var waits = new[] { new Wait("a", 0, long.MaxValue, true) };
            Assert.That(Calculate(Pallets, "v", null, 0, 1, 1).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Calculate(Pallets, "v", waits, 0, 1, 2).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Calculate(Pallets, "v", waits, 0, 1, 1).FeeGrosze, Is.EqualTo(long.MaxValue));
            Assert.That(Calculate(Pallets, "v", waits, 0, long.MaxValue, 1).Blocks, Is.EqualTo(1));
        }
    }
}
