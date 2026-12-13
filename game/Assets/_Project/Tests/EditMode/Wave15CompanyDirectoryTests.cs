using System;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and coordinates belong to in-memory fixtures.
    public sealed class Wave15CompanyDirectoryTests
    {
        const string Region = "bialystok-industrial-c";

        [Test]
        public void SameLocalNumberResolvesBothGlobalEntrances()
        {
            var directory = CompanyDirectory.CreateBialystokSample();
            Assert.AreEqual(2, directory.Count);
            Assert.IsTrue(directory.TryGetGate(Region, "sklad-leszczyny", "1", out var depot));
            Assert.IsTrue(directory.TryGetGate(Region, "chlodnia-olszynki", "1", out var coldStore));
            Assert.AreEqual((773120.125, 619410.375, 141.25), depot.GlobalPosition);
            Assert.AreEqual((773362.625, 619216.875, 142.5), coldStore.GlobalPosition);
            Assert.AreEqual("Skład Leszczyny", depot.CompanyName);
            Assert.IsFalse(directory.TryGetGate(Region, depot.CompanyName, "1", out _));
        }

        [Test]
        public void RegionAndGateAreIndependentEvenWithIdenticalLabels()
        {
            var first = new Gate("a", "c", "1", "Magazyn", 773120.001, 2, 3);
            var second = new Gate("b", "c", "1", "Magazyn", 4, 5, 6);
            var third = new Gate("a", "c", "2", "Magazyn", 7, 8, 9);
            var entries = new[] { first, second, third };
            var directory = new CompanyDirectory(CompanyDirectory.Schema, entries);
            entries[0] = third;
            Assert.IsTrue(directory.TryGetGate("a", "c", "1", out var gate));
            Assert.AreEqual(773120.001, gate.GlobalPosition.East);
            Assert.IsTrue(directory.TryGetGate("b", "c", "1", out gate));
            Assert.AreSame(second, gate);
            Assert.IsTrue(directory.TryGetGate("a", "c", "2", out gate));
            Assert.AreSame(third, gate);
            Assert.IsFalse(directory.TryGetGate("b", "c", "2", out gate));
            Assert.IsNull(gate);
        }

        [Test]
        public void DuplicateFailsAtConstructionDespiteChangedNameAndPosition()
        {
            var error = Assert.Throws<FormatException>(() => new CompanyDirectory(CompanyDirectory.Schema, new[]
            {
                new Gate("r", "c", "1", "Dawna nazwa", 1, 2, 3),
                new Gate("r", "c", "1", "Nowa nazwa", 4, 5, 6)
            }));
            StringAssert.Contains("r/c/1", error.Message);
        }

        [Test]
        public void RejectsUnknownVersion()
        {
            var entries = new[] { new Gate("r", "c", "1", "Magazyn", 1, 2, 3) };
            Assert.Throws<FormatException>(() => new CompanyDirectory("truck-sim-pl/company-directory/2", entries));
        }

        [TestCase(null, "c", "1")]
        [TestCase("r", " ", "1")]
        [TestCase("r", "c", "")]
        [TestCase("r", "c", "1 ")]
        public void InvalidIdCannotEnterIndex(string region, string company, string gate)
        {
            Assert.Throws<FormatException>(() => new Gate(region, company, gate, "Magazyn", 1, 2, 3));
        }

        [TestCase(double.NaN, 2d, 3d)]
        [TestCase(1d, double.PositiveInfinity, 3d)]
        [TestCase(1d, 2d, double.NegativeInfinity)]
        public void RejectsNonFinitePosition(double east, double north, double height)
        {
            Assert.Throws<FormatException>(() => new Gate("r", "c", "1", "Magazyn", east, north, height));
        }
    }
}
