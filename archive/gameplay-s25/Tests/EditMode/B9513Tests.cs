using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PotteryRunCustody;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional workshops, trays and operations.
    public class B9513Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const Operation Issue = Operation.Issue;
        const Operation Return = Operation.Return;
        readonly string[] shops = { "a", "Z" };
        readonly (string, string)[] trays = { ("3", "a"), ("2", "Z"), ("1", "Z") };

        Result Run(params (string, string, Operation)[] log) =>
            Replay(Pallets, shops, trays, log).Result;

        [Test]
        public void ReturnAllowsReissue()
        {
            var r = Run(("1", "Z", Issue), ("3", "a", Issue), ("1", "Z", Return),
                ("1", "Z", Issue), ("3", "a", Return));
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.IsNull(r.FailureIndex);
            Assert.AreEqual(new[] { ("Z", "1", false), ("Z", "2", true), ("a", "3", true) }, r.State);
        }

        [Test]
        public void WrongReturnStopsBeforeLaterCorrectionAndBadData()
        {
            var r = Run(("1", "Z", Issue), ("1", "a", Return), ("1", "Z", Return), default);
            Assert.AreEqual(Outcome.IllegalOperation, r.Status);
            Assert.AreEqual(1, r.FailureIndex);
            Assert.AreEqual(new[] { ("Z", "1", false), ("Z", "2", true), ("a", "3", true) }, r.State);
        }

        [Test]
        public void InitialAndRepeatedOperations()
        {
            Assert.AreEqual(new[] { ("Z", "1", true), ("Z", "2", true), ("a", "3", true) }, Run().State);
            Assert.AreEqual(0, Run(("1", "Z", Return)).FailureIndex);
            Assert.AreEqual(Outcome.IllegalOperation, Run(("1", "a", Issue)).Status);
            Assert.AreEqual(1, Run(("1", "Z", Issue), ("1", "Z", Issue)).FailureIndex);
            Assert.AreEqual(2, Run(("1", "Z", Issue), ("1", "Z", Return), ("1", "Z", Return)).FailureIndex);
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Replay(null, null, null, null);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Result);
            Assert.AreEqual(CargoFit.Verdict.Compatible, Replay(Pallets, shops, trays, null).Fit);
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            var empty = System.Array.Empty<(string, string, Operation)>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, shops, trays, null).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "Z", "a", "Z" }, trays, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, shops, new[] { trays[0], trays[0] }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, shops, new[] { (" ", "Z") }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, shops, new[] { ("1", "z") }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Run(("4", "Z", Issue)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(("1", "z", Return)).Status);
            var r = Run(("3", "a", Issue), ("1", "Z", (Operation)int.MaxValue));
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.AreEqual(1, r.FailureIndex);
            Assert.AreEqual(("a", "3", false), r.State[2]);
        }

        [Test]
        public void StableAndPreservesInputs()
        {
            var log = new[] { ("3", "a", Issue), ("1", "Z", Issue) };
            var original = log.Clone();
            var first = Run(log);
            Assert.AreEqual(first.State, Run(log).State);
            Assert.AreEqual(original, log);
            Assert.AreEqual(new[] { "a", "Z" }, shops);
            Assert.AreEqual(new[] { ("3", "a"), ("2", "Z"), ("1", "Z") }, trays);
        }
    }
}
