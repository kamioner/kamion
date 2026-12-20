using NUnit.Framework;
using Game.Gameplay;
using Gate = Game.Gameplay.DockTransferGate;
using S = Game.Gameplay.DockTransferGate.Status;
using F = Game.Gameplay.CargoFit.Feature;
using Scan = Game.Gameplay.DockTransferGate.Scan;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public sealed class B2115Tests
    {
        static Scan Load(string id) => new Scan(id, Gate.Operation.Load);
        static Scan Undo(string id) => new Scan(id, Gate.Operation.Undo);

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Assert.AreEqual(S.Unknown, Gate.Check(null, null, null).State);
            Assert.AreEqual(S.Unknown, Gate.Check((F)128, null, null).State);
            Assert.AreEqual(S.Incompatible, Gate.Check(F.None, null, null).State);
            Assert.AreEqual(S.InvalidInput, Gate.Check(F.Pallets, null, null).State);
        }

        [Test]
        public void UndoForeignAndReload()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" },
                new[] { Load("X"), Load("A"), Undo("X"), Undo("A"), Load("A") });
            Assert.AreEqual(S.Ready, r.State);
            Assert.AreEqual(true, r.CanClose);
            CollectionAssert.AreEqual(new[] { "A" }, r.OnBoard);
            Assert.AreEqual(0, r.Foreign.Count);
            Assert.AreEqual(0, r.InvalidUndos.Count);
        }

        [Test]
        public void DuplicateDoesNotAddAnotherUnit()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" }, new[] { Load("A"), Load("A") });
            Assert.AreEqual(false, r.CanClose);
            CollectionAssert.AreEqual(new[] { "A" }, r.OnBoard);
            CollectionAssert.AreEqual(new[] { "A" }, r.DuplicateLoads);
        }

        [Test]
        public void InvalidUndoSurvivesMatchingFinalLoad()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" },
                new[] { Undo("X"), Undo("A"), Undo("X"), Load("A") });
            Assert.AreEqual(S.Blocked, r.State);
            Assert.AreEqual(false, r.CanClose);
            CollectionAssert.AreEqual(new[] { "X", "A", "X" }, r.InvalidUndos);
        }

        [Test]
        public void DifferencesAreOrdinalAndDetached()
        {
            var ids = new[] { "Z", "A", "B" };
            var scans = new[] { Load("a"), Load("B"), Load("X") };
            var r = Gate.Check(F.Pallets, ids, scans);
            Assert.AreEqual("Z", ids[0]);
            Assert.AreEqual("a", scans[0].Id);
            ids[0] = "X";
            scans[0] = Undo("B");
            CollectionAssert.AreEqual(new[] { "A", "Z" }, r.Missing);
            CollectionAssert.AreEqual(new[] { "X", "a" }, r.Foreign);
            CollectionAssert.AreEqual(new[] { "B", "X", "a" }, r.OnBoard);
            Assert.AreEqual(false, r.CanClose);
        }

        [Test]
        public void MissingAloneBlocks()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" }, new Scan[0]);
            Assert.AreEqual(false, r.CanClose);
            CollectionAssert.AreEqual(new[] { "A" }, r.Missing);
        }

        [Test]
        public void RejectMalformedWithoutPartialResults()
        {
            var ids = new[] { "A" };
            Assert.AreEqual(S.InvalidInput, Gate.Check(F.Pallets, ids, null).State);
            Assert.AreEqual(S.InvalidInput, Gate.Check(F.Pallets, new[] { "A", "A" }, new Scan[0]).State);
            Assert.AreEqual(S.InvalidInput, Gate.Check(F.Pallets, new string[] { null }, new Scan[0]).State);
            Assert.AreEqual(S.InvalidInput, Gate.Check(F.Pallets, ids, new[] { Load(" ") }).State);
            var r = Gate.Check(F.Pallets, ids, new[] { Load("A"), new Scan("B", (Gate.Operation)int.MaxValue) });
            Assert.AreEqual(S.InvalidInput, r.State);
            Assert.AreEqual(0, r.OnBoard.Count);
        }
    }
}
