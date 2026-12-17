using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GrainGrade;

namespace Game.Tests.EditMode
{
    public class B2703Tests
    {
        // WORKING_VALUE — synthetic samples and limits in basis points.
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly (string, int, int, int)[] Rules =
            { ("Z", 1400, 200, 1250), ("A", 1500, 300, 1100) };

        [Test]
        public void InclusiveThresholdsAndPriority()
        {
            var top = Evaluate(Bulk, 1400, 200, 1250, Rules);
            Assert.AreEqual(Status.Accepted, top.Outcome);
            Assert.AreEqual("Z", top.GradeId);
            Assert.AreEqual(0, top.Rejected.Count);

            var lower = Evaluate(Bulk, 1400, 200, 1249, Rules);
            Assert.AreEqual(Status.Accepted, lower.Outcome);
            Assert.AreEqual("A", lower.GradeId);
            Assert.AreEqual(1, lower.Rejected.Count);
            Assert.AreEqual(("Z", Reason.LowProtein), lower.Rejected[0]);
        }

        [Test]
        public void AllFailuresInPriorityOrder()
        {
            var result = Evaluate(Bulk, 1501, 201, 1100, Rules);
            Assert.AreEqual(Status.NoMatch, result.Outcome);
            Assert.IsNull(result.GradeId);
            Assert.AreEqual(2, result.Rejected.Count);
            Assert.AreEqual(("Z", Reason.ExcessMoisture | Reason.ExcessImpurities | Reason.LowProtein), result.Rejected[0]);
            Assert.AreEqual(("A", Reason.ExcessMoisture), result.Rejected[1]);
        }

        [Test]
        public void InvalidSampleOrRules()
        {
            Assert.AreEqual(Status.InvalidInput, Evaluate(Bulk, int.MinValue, 0, 0, Rules).Outcome);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Bulk, 0, 0, int.MaxValue, Rules).Outcome);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Bulk, 0, 0, 0, null).Outcome);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Bulk, 0, 0, 0,
                new[] { ("Z", 0, 0, 0), ("A", 0, 10001, 0) }).Outcome);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Bulk, 0, 0, 0,
                new[] { Rules[0], Rules[0] }).Outcome);
        }

        [Test]
        public void CargoFitBeforeValidation()
        {
            var unknown = Evaluate(null, -1, 0, 0, null);
            Assert.AreEqual(Status.Unknown, unknown.Outcome);
            Assert.IsNull(unknown.GradeId);
            Assert.AreEqual(0, unknown.Rejected.Count);
            var missing = Evaluate(CargoFit.Feature.None, -1, 0, 0, null);
            Assert.AreEqual(Status.Incompatible, missing.Outcome);
            Assert.IsNull(missing.GradeId);
            Assert.AreEqual(0, missing.Rejected.Count);
        }
    }
}
