using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashScoreboardCustody;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament manifest and handovers.
    public class B10613Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] Holders = { "auto", "baza", "A", "B" };
        static readonly (string, string)[] Start = { ("a", "baza"), ("Z", "auto") };

        [Test]
        public void SameMinuteAndMidnightAreRepeatable()
        {
            var moves = new[] { (1439L, "Z", "auto", "B"), (1439L, "Z", "B", "A"),
                (1440L, "a", "baza", "auto"), (long.MaxValue, "a", "auto", "baza") };
            var original = moves.Clone();
            var manifest = Start.Clone();
            var holders = Holders.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Replay(Pallets, Holders, Start, moves);
                Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.State.Status, Is.EqualTo(Outcome.Completed));
                Assert.That(result.State.ErrorIndex, Is.Null);
                Assert.That(result.State.Locations.Keys, Is.EqualTo(new[] { "Z", "a" }));
                Assert.That(result.State.Locations.Values, Is.EqualTo(new[] { "A", "baza" }));
            }
            Assert.That(moves, Is.EqualTo(original));
            Assert.That(Start, Is.EqualTo(manifest));
            Assert.That(Holders, Is.EqualTo(holders));
        }

        [TestCase("Z", "B", "auto", 7L, Outcome.SenderMismatch)]
        [TestCase("z", "A", "auto", 7L, Outcome.InvalidData)]
        [TestCase("Z", "X", "auto", 7L, Outcome.InvalidData)]
        [TestCase("Z", "A", "X", 7L, Outcome.InvalidData)]
        [TestCase("Z", "A", "A", 7L, Outcome.InvalidData)]
        [TestCase("Z", "A", "auto", 6L, Outcome.InvalidData)]
        public void FirstErrorPreservesPrefix(string board, string from, string to, long minute, Outcome expected)
        {
            var state = Replay(Pallets, Holders, Start, new[] { (7L, "Z", "auto", "A"),
                (minute, board, from, to), (8L, "a", "baza", "B") }).State;
            Assert.That(state.Status, Is.EqualTo(expected));
            Assert.That(state.ErrorIndex, Is.EqualTo(1));
            Assert.That(state.Locations.Values, Is.EqualTo(new[] { "A", "baza" }));
        }

        [Test]
        public void NegativeMinuteLeavesManifestIntact()
        {
            var state = Replay(Pallets, Holders, Start, new[] { (-1L, "Z", "auto", "B") }).State;
            Assert.That(state.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(state.ErrorIndex, Is.EqualTo(0));
            Assert.That(state.Locations.Values, Is.EqualTo(new[] { "auto", "baza" }));
        }

        [Test]
        public void RejectsInvalidSetupWithoutPartialManifest()
        {
            var empty = System.Array.Empty<(long, string, string, string)>();
            foreach (var entries in new[] { new[] { ("Z", "A"), ("Z", "B") },
                new[] { (" ", "A") }, new[] { ("Z", "X") }, null })
            {
                var state = Replay(Pallets, Holders, entries, empty).State;
                Assert.That(state.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(state.ErrorIndex, Is.Null);
                Assert.That(state.Locations, Is.Null);
            }
            Assert.That(Replay(Pallets, new[] { "A", "A" }, new[] { ("Z", "A") }, empty).State.Status,
                Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void ChecksVehicleBeforeReadingInputs()
        {
            var unknown = Replay(null, null, null, null);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null);
            Assert.That(unknown.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.State, Is.Null);
            Assert.That(incompatible.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(incompatible.State, Is.Null);
        }
    }
}
