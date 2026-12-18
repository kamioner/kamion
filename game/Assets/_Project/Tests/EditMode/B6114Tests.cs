using System;
using System.Linq;
using NUnit.Framework;
using Game.Gameplay;
using P = Game.Gameplay.FossilTourReturn.Placement;
using static Game.Gameplay.FossilTourReturn;

namespace Game.Tests.EditMode
{
    public class B6114Tests
    {
        // WORKING_VALUE: synthetic fragment and crate IDs.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly P A = new P("A", "1");
        static readonly P B = new P("B", "2");
        static readonly P A2 = new P("A", "2");
        static readonly P B1 = new P("B", "1");
        static readonly P[] Empty = Array.Empty<P>();

        [Test]
        public void CompleteInReverseOrder()
        {
            var result = Compare(Pallets | CargoFit.Feature.Refrigeration, new[] { A, B }, new[] { B, A });
            Assert.IsTrue(result.Status == CargoFit.Verdict.Compatible);
            Assert.IsTrue(result.Result.Missing.Count == 0);
            Assert.IsTrue(result.Result.Foreign.Count == 0);
            Assert.IsTrue(result.Result.WrongCrate.Count == 0);
            Assert.IsTrue(result.Result.Repeated.Count == 0);
        }

        [Test]
        public void EqualCountsHideSwap()
        {
            var r = Compare(Pallets, new[] { B, A }, new[] { A2, B1 }).Result;
            Assert.IsTrue(r.WrongCrate.SequenceEqual(new[] { (B, B1), (A, A2) }));
            Assert.IsTrue(r.Missing.Count == 0);
            Assert.IsTrue(r.Foreign.Count == 0);
            Assert.IsTrue(r.Repeated.Count == 0);
        }

        [Test]
        public void FirstScanWinsEvenWhenLaterCorrected()
        {
            var r = Compare(Pallets, new[] { A, B }, new[] { A2, B, A, B1, A }).Result;
            Assert.IsTrue(r.WrongCrate.SequenceEqual(new[] { (A, A2) }));
            Assert.IsTrue(r.Repeated.SequenceEqual(new[] { A, B1, A }));
        }

        [Test]
        public void ForeignIdIsOrdinalAndRepeatedSeparately()
        {
            var other = new P("a", "1");
            var later = new P("a", "2");
            var r = Compare(Pallets, new[] { A }, new[] { other, B, later }).Result;
            Assert.IsTrue(r.Missing.SequenceEqual(new[] { A }));
            Assert.IsTrue(r.Foreign.SequenceEqual(new[] { other, B }));
            Assert.IsTrue(r.Repeated.SequenceEqual(new[] { later }));
            Assert.IsTrue(r.WrongCrate.Count == 0);
        }

        [Test]
        public void EmptyLists()
        {
            Assert.IsTrue(Compare(Pallets, Empty, Empty).Result.Missing.Count == 0);
            Assert.IsTrue(Compare(Pallets, new[] { B, A }, Empty).Result.Missing.SequenceEqual(new[] { B, A }));
            Assert.IsTrue(Compare(Pallets, Empty, new[] { A }).Result.Foreign.Single().Equals(A));
        }

        [Test]
        public void GatePrecedesManifest()
        {
            var unknown = Compare(null, null, null);
            Assert.IsTrue(unknown.Status == CargoFit.Verdict.Unknown);
            Assert.IsTrue(unknown.Result == null);
            var invalid = Compare((CargoFit.Feature)(-1), Empty, Empty);
            Assert.IsTrue(invalid.Status == CargoFit.Verdict.Unknown);
            Assert.IsTrue(invalid.Result == null);
            var denied = Compare(CargoFit.Feature.None, null, null);
            Assert.IsTrue(denied.Status == CargoFit.Verdict.Incompatible);
            Assert.IsTrue(denied.Result == null);
        }

        [Test]
        public void InvalidData()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, Empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { A, A }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { A, A2 }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { default(P) }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { new P("A", " ") }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new[] { new P("", "1") }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new[] { A, new P("A", null) }));
        }

        [Test]
        public void RepeatableWithoutMutation()
        {
            var sent = new[] { B, A };
            var scans = new[] { A2, new P("X", "2"), A };
            var original = scans.ToArray();
            var x = Compare(Pallets, sent, scans).Result;
            var y = Compare(Pallets, sent, scans).Result;
            Assert.IsTrue(sent.SequenceEqual(new[] { B, A }));
            Assert.IsTrue(scans.SequenceEqual(original));
            Assert.IsTrue(x.Missing.SequenceEqual(y.Missing));
            Assert.IsTrue(x.Foreign.SequenceEqual(y.Foreign));
            Assert.IsTrue(x.Repeated.SequenceEqual(y.Repeated));
            Assert.IsTrue(x.WrongCrate.SequenceEqual(y.WrongCrate));
        }
    }
}
