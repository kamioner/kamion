using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressPlateCustody;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample plate numbers and custody events.
    public class B9414Tests
    {
        [Test]
        public void ReturnAllowsReissue()
        {
            var initial = new[] { ("2", "M"), ("10", "M") };
            var events = new[] { ("2", "M", "B"), ("2", "B", "M"), ("2", "M", "A") };
            var result = Replay(Feature.Pallets, initial, events);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(-1, result.ErrorIndex);
            CollectionAssert.AreEqual(new[] { "10", "2" }, result.Holders.Keys);
            CollectionAssert.AreEqual(new[] { "M", "A" }, result.Holders.Values);
            Assert.AreEqual(("2", "M"), initial[0]);
            CollectionAssert.AreEqual(new[] { ("2", "M", "B"), ("2", "B", "M"), ("2", "M", "A") }, events);
            var again = Replay(Feature.Pallets, initial, events);
            Assert.AreEqual(result.Status, again.Status);
            CollectionAssert.AreEqual(result.Holders, again.Holders);
        }

        [Test]
        public void DoubleIssueStopsBeforeSecondTransfer()
        {
            var result = Replay(Feature.Pallets, new[] { ("1", "M"), ("2", "M") },
                new[] { ("1", "M", "A"), ("1", "M", "B"), ("2", "M", "C") });
            Assert.AreEqual(Outcome.WrongHolder, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual("A", result.Holders["1"]);
            Assert.AreEqual("M", result.Holders["2"]);
        }

        [Test]
        public void SenderIsCaseSensitive()
        {
            var result = Replay(Feature.Pallets, new[] { ("1", "M") }, new[] { ("1", "m", "A") });
            Assert.AreEqual(Outcome.WrongHolder, result.Status);
            Assert.AreEqual(0, result.ErrorIndex);
            Assert.AreEqual("M", result.Holders["1"]);
        }

        [Test]
        public void InvalidDefinitionsAndTransfers()
        {
            var initial = new[] { ("1", "M") };
            var duplicate = Replay(Feature.Pallets, new[] { ("1", "M"), ("1", "A") },
                new (string, string, string)[0]);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Holders);
            var missing = Replay(Feature.Pallets, initial, new[] { ("9", "M", "A") });
            Assert.AreEqual(Outcome.InvalidData, missing.Status);
            Assert.AreEqual(0, missing.ErrorIndex);
            Assert.IsNull(missing.Holders);
            Assert.AreEqual(Outcome.InvalidData, Replay(Feature.Pallets, initial, new[] { ("1", "M", " ") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Feature.Pallets, null, null).Status);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Replay(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NoPlan, unknown.Status);
            Assert.IsNull(unknown.Holders);
            var incompatible = Replay(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NoPlan, incompatible.Status);
            Assert.IsNull(incompatible.Holders);
        }
    }
}
