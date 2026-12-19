using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stand IDs and manifests.
    public class B7010Tests
    {
        [Test]
        public void CompleteBeforeUnorderedTail()
        {
            var check = DetourDrop.Check(Feature.Pallets | Feature.LooseBulk,
                new[] { "B", "A", "X" }, new[] { "A", "B" });
            Assert.AreEqual(Verdict.Compatible, check.Status);
            Assert.AreEqual(new[] { "B", "A" }, check.Result.AccessiblePrefix);
            Assert.IsNull(check.Result.FirstBlocker);
            Assert.IsEmpty(check.Result.RemainingIds);
        }

        [Test]
        public void BlockedAtDoors()
        {
            var result = DetourDrop.Check(Feature.Pallets,
                new[] { "X", "Y", "A" }, new[] { "A" }).Result;
            Assert.IsEmpty(result.AccessiblePrefix);
            Assert.AreEqual("X", result.FirstBlocker);
            Assert.AreEqual(new[] { "A" }, result.RemainingIds);
        }

        [Test]
        public void RepeatablePartialAccess()
        {
            var stack = new[] { "B", "X", "a", "A" };
            var order = new[] { "a", "A", "B" };
            for (int i = 0; i < 2; i++)
            {
                var result = DetourDrop.Check(Feature.Pallets, stack, order).Result;
                Assert.AreEqual(new[] { "B" }, result.AccessiblePrefix);
                Assert.AreEqual("X", result.FirstBlocker);
                Assert.AreEqual(new[] { "A", "a" }, result.RemainingIds);
            }
            Assert.AreEqual(new[] { "B", "X", "a", "A" }, stack);
            Assert.AreEqual(new[] { "a", "A", "B" }, order);
        }

        [Test]
        public void EmptyStop()
        {
            var result = DetourDrop.Check(Feature.Pallets,
                Array.Empty<string>(), Array.Empty<string>()).Result;
            Assert.IsEmpty(result.AccessiblePrefix);
            Assert.IsNull(result.FirstBlocker);
            Assert.IsEmpty(result.RemainingIds);
        }

        [Test]
        public void MissingEvenBehindBlocker()
        {
            Assert.Throws<ArgumentException>(() => DetourDrop.Check(Feature.Pallets,
                new[] { "X", "A" }, new[] { "A", "Z" }));
        }

        [Test]
        public void RejectMalformedManifests()
        {
            var one = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => DetourDrop.Check(Feature.Pallets, null, one));
            Assert.Throws<ArgumentNullException>(() => DetourDrop.Check(Feature.Pallets, one, null));
            foreach (var bad in new[] { new[] { "A", "A" }, new[] { "A", null },
                new[] { "A", "" }, new[] { "A", " " }, new[] { "A", " A" } })
            {
                Assert.Throws<ArgumentException>(() => DetourDrop.Check(Feature.Pallets, bad, one));
                Assert.Throws<ArgumentException>(() => DetourDrop.Check(Feature.Pallets, one, bad));
            }
        }

        [Test]
        public void UnknownDeclaration()
        {
            foreach (var declared in new Feature?[] { null, (Feature)(-1) })
            {
                var check = DetourDrop.Check(declared, null, null);
                Assert.AreEqual(Verdict.Unknown, check.Status);
                Assert.IsNull(check.Result);
            }
        }

        [Test]
        public void NoPallets()
        {
            var check = DetourDrop.Check(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, check.Status);
            Assert.IsNull(check.Result);
        }
    }
}
