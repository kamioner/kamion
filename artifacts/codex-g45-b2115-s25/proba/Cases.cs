using System;
using System.Linq;
using Game.Gameplay;
using Gate = Game.Gameplay.DockTransferGate;
using S = Game.Gameplay.DockTransferGate.Status;
using F = Game.Gameplay.CargoFit.Feature;
using Scan = Game.Gameplay.DockTransferGate.Scan;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public sealed class Cases
    {
        static Scan Load(string id) => new Scan(id, Gate.Operation.Load);
        static Scan Undo(string id) => new Scan(id, Gate.Operation.Undo);


        public void DeclarationPrecedesValidation()
        {
            Probe.Equal(S.Unknown, Gate.Check(null, null, null).State);
            Probe.Equal(S.Unknown, Gate.Check((F)128, null, null).State);
            Probe.Equal(S.Incompatible, Gate.Check(F.None, null, null).State);
            Probe.Equal(S.InvalidInput, Gate.Check(F.Pallets, null, null).State);
        }


        public void UndoForeignAndReload()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" },
                new[] { Load("X"), Load("A"), Undo("X"), Undo("A"), Load("A") });
            Probe.Equal(S.Ready, r.State);
            Probe.Equal(true, r.CanClose);
            Probe.Sequence(new[] { "A" }, r.OnBoard);
            Probe.Equal(0, r.Foreign.Count);
            Probe.Equal(0, r.InvalidUndos.Count);
        }


        public void DuplicateDoesNotAddAnotherUnit()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" }, new[] { Load("A"), Load("A") });
            Probe.Equal(false, r.CanClose);
            Probe.Sequence(new[] { "A" }, r.OnBoard);
            Probe.Sequence(new[] { "A" }, r.DuplicateLoads);
        }


        public void InvalidUndoSurvivesMatchingFinalLoad()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" },
                new[] { Undo("X"), Undo("A"), Undo("X"), Load("A") });
            Probe.Equal(S.Blocked, r.State);
            Probe.Equal(false, r.CanClose);
            Probe.Sequence(new[] { "X", "A", "X" }, r.InvalidUndos);
        }


        public void DifferencesAreOrdinalAndDetached()
        {
            var ids = new[] { "Z", "A", "B" };
            var scans = new[] { Load("a"), Load("B"), Load("X") };
            var r = Gate.Check(F.Pallets, ids, scans);
            Probe.Equal("Z", ids[0]);
            Probe.Equal("a", scans[0].Id);
            ids[0] = "X";
            scans[0] = Undo("B");
            Probe.Sequence(new[] { "A", "Z" }, r.Missing);
            Probe.Sequence(new[] { "X", "a" }, r.Foreign);
            Probe.Sequence(new[] { "B", "X", "a" }, r.OnBoard);
            Probe.Equal(false, r.CanClose);
        }


        public void MissingAloneBlocks()
        {
            var r = Gate.Check(F.Pallets, new[] { "A" }, new Scan[0]);
            Probe.Equal(false, r.CanClose);
            Probe.Sequence(new[] { "A" }, r.Missing);
        }


        public void RejectMalformedWithoutPartialResults()
        {
            var ids = new[] { "A" };
            Probe.Equal(S.InvalidInput, Gate.Check(F.Pallets, ids, null).State);
            Probe.Equal(S.InvalidInput, Gate.Check(F.Pallets, new[] { "A", "A" }, new Scan[0]).State);
            Probe.Equal(S.InvalidInput, Gate.Check(F.Pallets, new string[] { null }, new Scan[0]).State);
            Probe.Equal(S.InvalidInput, Gate.Check(F.Pallets, ids, new[] { Load(" ") }).State);
            var r = Gate.Check(F.Pallets, ids, new[] { Load("A"), new Scan("B", (Gate.Operation)int.MaxValue) });
            Probe.Equal(S.InvalidInput, r.State);
            Probe.Equal(0, r.OnBoard.Count);
        }
    }
}

