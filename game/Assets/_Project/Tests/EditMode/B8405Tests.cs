using System;
using Game.Gameplay;
using NUnit.Framework;
using Access = Game.Gameplay.MicrofilmStackAccess;
using Tray = Game.Gameplay.MicrofilmStackAccess.Tray;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tray and branch IDs.
    public class B8405Tests
    {
        [Test]
        public void RestoresBufferBetweenStacksAndPreservesInput()
        {
            var first = new[] { new Tray("Z", "B"), new Tray("1", "A"), new Tray("C", "B"),
                new Tray("2", "A"), new Tray("bottom", "B") };
            var second = new[] { new Tray("a", "a"), new Tray("3", "A") };
            var stacks = new[] { first, new[] { new Tray("skip", "B") }, second };
            var copy = Array.ConvertAll(stacks, s => (Tray[])s.Clone());
            for (int i = 0; i < 2; i++)
            {
                var check = Access.Check(Feature.Pallets | Feature.Refrigeration, "A", stacks);
                Assert.AreEqual(Verdict.Compatible, check.Status);
                CollectionAssert.AreEqual(new[] { "Z", "C", "a" }, check.Result.TemporaryTrayIds);
                Assert.AreEqual(2, check.Result.PeakBufferTrays);
                Assert.AreEqual(copy, stacks);
            }
        }

        [Test]
        public void CountsSharedBlockerOnce()
        {
            var plan = Access.Check(Feature.Pallets, "A", new[] {
                new Tray("x", "B"), new Tray("1", "A"), new Tray("2", "A") }).Result;
            CollectionAssert.AreEqual(new[] { "x" }, plan.TemporaryTrayIds);
            Assert.AreEqual(1, plan.PeakBufferTrays);
        }

        [Test]
        public void DirectAccessNeedsNoBuffer()
        {
            var plan = Access.Check(Feature.Pallets, "A", Array.Empty<Tray>(),
                new[] { new Tray("x", "A"), new Tray("X", "B") }).Result;
            Assert.IsEmpty(plan.TemporaryTrayIds);
            Assert.AreEqual(0, plan.PeakBufferTrays);
        }

        [Test]
        public void MissingShipmentHasNoPlan()
        {
            var check = Access.Check(Feature.Pallets, "A", new[] { new Tray("x", "B") });
            Assert.AreEqual(Verdict.Compatible, check.Status);
            Assert.IsNull(check.Result);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        public void ChecksVehicleFirst(Feature? declared, Verdict expected)
        {
            var check = Access.Check(declared, null, null);
            Assert.AreEqual(expected, check.Status);
            Assert.IsNull(check.Result);
        }

        [Test]
        public void RejectsMalformedManifestEvenBelowDelivery()
        {
            const Feature p = Feature.Pallets;
            Assert.Throws<ArgumentException>(() => Access.Check(p, " "));
            Assert.Throws<ArgumentNullException>(() => Access.Check(p, "A", null));
            Assert.Throws<ArgumentException>(() => Access.Check(p, "A", new Tray[][] { null }));
            Assert.Throws<ArgumentException>(() => Access.Check(p, "A", new[] { default(Tray) }));
            Assert.Throws<ArgumentException>(() => Access.Check(p, "A", new[] { new Tray("x", " ") }));
            Assert.Throws<ArgumentException>(() => Access.Check(p, "A",
                new[] { new Tray("x", "A") }, new[] { new Tray("y", "A"), new Tray("x", "B") }));
        }
    }
}
