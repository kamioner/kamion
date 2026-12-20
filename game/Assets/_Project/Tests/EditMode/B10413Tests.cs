using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueTimerCustody;

namespace Game.Tests.EditMode
{
    // Fictional scenario, WORKING_VALUE.
    public class B10413Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly string[] courts = { "B", "A" };
        private static (string Id, Equipment Kind, string Location)[] NewManifest() => new[]
        {
            ("s", Equipment.Stopwatch, "auto"),
            ("P", Equipment.DistanceGauge, "A")
        };

        private readonly (string Id, Equipment Kind, string Location)[] manifest = NewManifest();

        private Result RunMoves(params (long Minute, string Id, string From, string To)[] moves)
            => Replay(Pallets, "auto", "baza", courts, manifest, moves).State;

        [Test]
        public void SameMinuteChainAndRepeat()
        {
            var moves = new[] { (1440L, "s", "auto", "B"), (1440L, "s", "B", "A"),
                (long.MaxValue, "P", "A", "baza") };
            var original = moves.ToArray();
            var before = manifest.ToArray();
            var result = Replay(Pallets, "auto", "baza", courts, manifest, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.State.Status);
            Assert.IsNull(result.State.ErrorIndex);
            var positions = result.State.Positions;
            Assert.AreEqual("P,s", string.Join(",", positions.Keys));
            Assert.AreEqual((Equipment.Stopwatch, "A"), positions["s"]);
            Assert.AreEqual((Equipment.DistanceGauge, "baza"), positions["P"]);
            Assert.IsTrue(positions.SequenceEqual(RunMoves(moves).Positions));
            Assert.IsTrue(original.SequenceEqual(moves));
            Assert.IsTrue(before.SequenceEqual(manifest));
            Assert.AreEqual("B,A", string.Join(",", courts));
        }

        [Test]
        public void WrongCourtStopsBeforeLaterErrors()
        {
            var state = RunMoves((0, "s", "auto", "B"), (0, "s", "A", "baza"),
                (1, "P", "A", "auto"), (2, "?", "A", "B"));
            Assert.AreEqual(Outcome.SenderMismatch, state.Status);
            Assert.AreEqual(1, state.ErrorIndex);
            Assert.AreEqual(2, state.Positions.Count);
            Assert.AreEqual((Equipment.Stopwatch, "B"), state.Positions["s"]);
            Assert.AreEqual((Equipment.DistanceGauge, "A"), state.Positions["P"]);
        }

        [Test]
        public void InvalidTransfers()
        {
            Assert.AreEqual(Outcome.InvalidData, RunMoves((-1, "s", "auto", "A")).Status);
            Assert.AreEqual(Outcome.InvalidData, RunMoves((0, "S", "auto", "A")).Status);
            Assert.AreEqual(Outcome.InvalidData, RunMoves((0, "s", "X", "A")).Status);
            Assert.AreEqual(Outcome.InvalidData, RunMoves((0, "s", "auto", "X")).Status);
            Assert.AreEqual(Outcome.InvalidData, RunMoves((0, "s", "auto", "auto")).Status);
            var state = RunMoves((5, "s", "auto", "A"), (4, "s", "A", "B"));
            Assert.AreEqual(Outcome.InvalidData, state.Status);
            Assert.AreEqual(1, state.ErrorIndex);
            Assert.AreEqual("A", state.Positions["s"].Location);
        }

        [Test]
        public void InvalidSetupNeverExposesPartialManifest()
        {
            var manifest = NewManifest();
            Result InvalidManifest() => Replay(Pallets, "auto", "baza", courts, manifest,
                System.Array.Empty<(long, string, string, string)>()).State;
            manifest[1].Id = "s";
            var state = InvalidManifest();
            Assert.AreEqual(Outcome.InvalidData, state.Status);
            Assert.AreEqual(0, state.Positions.Count);
            Assert.IsNull(state.ErrorIndex);
            manifest[1] = (" ", Equipment.Stopwatch, "A");
            Assert.AreEqual(Outcome.InvalidData, InvalidManifest().Status);
            manifest[1] = ("P", (Equipment)99, "A");
            Assert.AreEqual(Outcome.InvalidData, InvalidManifest().Status);
            manifest[1] = ("P", Equipment.DistanceGauge, "X");
            Assert.AreEqual(Outcome.InvalidData, InvalidManifest().Status);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Replay(null, null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.State);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.State);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, null, null, null, null).State.Status);
        }
    }
}

