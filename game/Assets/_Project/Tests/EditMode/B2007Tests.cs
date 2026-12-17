using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.ReceiptHoldScope;

namespace Game.Tests.EditMode
{
    public class B2007Tests
    {
        // WORKING_VALUE
        [Test]
        public void DeclarationGatesManifestValidation()
        {
            Assert.AreEqual(Verdict.Unknown, Resolve(null, null, null).Status);
            Assert.AreEqual(Verdict.Incompatible, Resolve(Feature.None, null, null).Status);
            Assert.AreEqual(Verdict.Unknown, Resolve((Feature)int.MaxValue, null, null).Status);
        }

        [Test]
        public void OverlapPreservesReasonsAndForeignPallet()
        {
            var manifest = new[] { ("D","P3","L2"), ("C","P2","L1"), ("B","P1","L2"), ("A","P1","L1") };
            var holds = new[]
            {
                new Hold(Target.Carton, "A", "scan"),
                new Hold(Target.Pallet, "P1", "seal"),
                new Hold(Target.Lot, "L1", "quality"),
                new Hold(Target.Pallet, "p1", "foreign")
            };
            var result = Resolve(Feature.Pallets, manifest, holds);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual("A,B,C", string.Join(",", result.Held.Keys));
            Assert.AreEqual("quality,scan,seal", string.Join(",", result.Held["A"]));
            Assert.AreEqual("seal", result.Held["B"].Single());
            Assert.AreEqual("quality", result.Held["C"].Single());
            Assert.AreEqual(holds[3], result.Unresolved.Single());
            Assert.AreEqual("D", manifest[0].Item1);
            Assert.AreEqual("A", holds[0].Id);
        }

        [Test]
        public void DeduplicatesReasonsAndOrdersMissingTargets()
        {
            var result = Resolve(Feature.Pallets, new[] { ("A","P","L") }, new[]
            {
                new Hold(Target.Lot, "P", "missing"),
                new Hold(Target.Pallet, "P", "seal"),
                new Hold(Target.Carton, "A", "seal"),
                new Hold(Target.Carton, "a", "missing")
            });
            Assert.AreEqual("seal", result.Held["A"].Single());
            Assert.AreEqual("a,P", string.Join(",", result.Unresolved.Select(h => h.Id)));
        }

        [Test]
        public void RejectsInvalidRowsAndHolds()
        {
            var rows = new[] { ("A","P","L") };
            Assert.Throws<ArgumentNullException>(() => Resolve(Feature.Pallets, null, Array.Empty<Hold>()));
            Assert.Throws<ArgumentNullException>(() => Resolve(Feature.Pallets, rows, null));
            Assert.Throws<ArgumentException>(() => Resolve(Feature.Pallets, new[] { rows[0], rows[0] }, Array.Empty<Hold>()));
            Assert.Throws<ArgumentException>(() => Resolve(Feature.Pallets, new[] { ("A"," ","L") }, Array.Empty<Hold>()));
            Assert.Throws<ArgumentException>(() => Resolve(Feature.Pallets, rows, new[] { new Hold(Target.Lot, "L", " ") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Resolve(Feature.Pallets, rows, new[] { new Hold((Target)int.MaxValue, "L", "x") }));
        }
    }
}
