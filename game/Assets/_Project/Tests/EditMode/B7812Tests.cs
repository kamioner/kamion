using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfClubs;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic serials and crates.
    public class B7812Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly (string, string)[] Empty = Array.Empty<(string, string)>();

        [Test]
        public void CorrectReturnsInScanOrder()
        {
            var clubs = new[] { ("A", "1"), ("a", "1") };
            var result = Reconcile(Pallets | Feature.LooseBulk, clubs, clubs);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Result.Returned);
            Assert.AreEqual(0, result.Result.Missing.Count);
            Assert.AreEqual(("A", "1", "1", Kind.Correct), result.Result.Events[0]);
            Assert.AreEqual(("a", "1", "1", Kind.Correct), result.Result.Events[1]);
        }

        [Test]
        public void FirstWrongCrateWinsAndForeignRepeatsAreDuplicates()
        {
            var clubs = new[] { ("z", "2"), ("K", "1"), ("B", "2") };
            var scans = new[] { ("K", "2"), ("X", "1"), ("K", "1"), ("X", "2") };
            var r = Reconcile(Pallets, clubs, scans).Result;
            Assert.AreEqual(1, r.Returned);
            Assert.AreEqual(4, r.Events.Count);
            Assert.AreEqual(("K", "2", "1", Kind.WrongCrate), r.Events[0]);
            Assert.AreEqual(("X", "1", (string)null, Kind.Foreign), r.Events[1]);
            Assert.AreEqual(("K", "1", "1", Kind.Duplicate), r.Events[2]);
            Assert.AreEqual(("X", "2", (string)null, Kind.Duplicate), r.Events[3]);
            Assert.AreEqual(2, r.Missing.Count);
            Assert.AreEqual(("B", "2"), r.Missing[0]);
            Assert.AreEqual(("z", "2"), r.Missing[1]);
        }

        [Test]
        public void FirstCorrectScanWinsAcrossCrates()
        {
            var r = Reconcile(Pallets, new[] { ("K", "1") },
                new[] { ("K", "1"), ("K", "2"), ("K", "1") }).Result;
            Assert.AreEqual(1, r.Returned);
            Assert.AreEqual(Kind.Correct, r.Events[0].Kind);
            Assert.AreEqual(Kind.Duplicate, r.Events[1].Kind);
            Assert.AreEqual(Kind.Duplicate, r.Events[2].Kind);
        }

        [Test]
        public void EmptyScansAndEmptyInventory()
        {
            var one = new[] { ("K", "1") };
            Assert.AreEqual(1, Reconcile(Pallets, one, Empty).Result.Missing.Count);
            Assert.AreEqual(0, Reconcile(Pallets, Empty, Empty).Result.Returned);
            var r = Reconcile(Pallets, Empty, one).Result;
            Assert.AreEqual(0, r.Returned);
            Assert.AreEqual(Kind.Foreign, r.Events[0].Kind);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Reconcile(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = Reconcile((Feature)(-1), null, null);
            Assert.AreEqual(Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var blocked = Reconcile(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsMalformedInputsAndRepeatedDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, Empty, null));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { (" ", "1") }, Empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { ("K", "") }, Empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, Empty, new[] { ((string)null, "1") }));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, Empty, new[] { ("K", " ") }));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { ("K", "1"), ("K", "2") }, Empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { ("K", "1"), ("K", "1") }, Empty));
        }

        [Test]
        public void RepeatableWithoutReorderingInputs()
        {
            var clubs = new[] { ("z", "2"), ("A", "1") };
            var scans = new[] { ("z", "1"), ("X", "2") };
            var first = Reconcile(Pallets, clubs, scans).Result;
            var next = Reconcile(Pallets, clubs, scans).Result;
            Assert.AreEqual(("z", "2"), clubs[0]);
            Assert.AreEqual(("A", "1"), clubs[1]);
            Assert.AreEqual(("z", "1"), scans[0]);
            Assert.AreEqual(("X", "2"), scans[1]);
            Assert.AreEqual(first.Returned, next.Returned);
            Assert.AreEqual(first.Events[0], next.Events[0]);
            Assert.AreEqual(first.Events[1], next.Events[1]);
            Assert.AreEqual(first.Missing[0], next.Missing[0]);
        }
    }
}
