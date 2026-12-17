using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using State = Game.Gameplay.FerryGate.State;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2202Tests
    {
        private const Feature P = Feature.Pallets;
        private const Feature R = Feature.Refrigeration;

        // WORKING_VALUE
        [Test]
        public void CheckGateScenarios()
        {
            Verify(P, P, 90, 100, 130, 10, Verdict.Compatible, State.Fits, 10, 20);
            Verify(P, P, 120, 100, 130, 10, Verdict.Compatible, State.Fits, 0, 0);
            Verify(P, P, 125, 100, 130, 10, Verdict.Compatible, State.Missed, 0, -5);
            Verify(P, null, 90, 100, 130, 10, Verdict.Unknown, State.Unknown, null, null);
            Verify(P, Feature.None, 90, 100, 130, 10, Verdict.Incompatible, State.Incompatible, null, null);
            Verify(P|R, P|R, 0, 0, 1, 0, Verdict.Compatible, State.Fits, 0, 1);
            Verify(P|R, P, 90, 100, 130, 10, Verdict.Incompatible, State.Incompatible, null, null);
            Verify(P, P, 130, 100, 130, 0, Verdict.Compatible, State.Missed, 0, 0);
            Verify(P, P, 131, 100, 130, 0, Verdict.Compatible, State.Missed, 0, -1);
            Verify(P, P, 1439, 1440, 1450, 10, Verdict.Compatible, State.Fits, 1, 0);
            Verify(P, P, 0, 0, 1, null, Verdict.Compatible, State.Unknown, null, null);
            Verify(P, P, null, 0, 1, 0, Verdict.Compatible, State.Unknown, null, null);
            Verify(P, P, 0, null, 1, 0, Verdict.Compatible, State.Unknown, null, null);
            Verify(P, P, 0, 0, null, 0, Verdict.Compatible, State.Unknown, null, null);
            Verify(P, P, 0, 1, 1, 0, Verdict.Compatible, State.InvalidRange, null, null);
            Verify(P, P, 0, 2, 1, 0, Verdict.Compatible, State.InvalidRange, null, null);
            Verify(P, P, -1, 0, 1, 0, Verdict.Compatible, State.InvalidRange, null, null);
            Verify(P, P, 0, -1, 1, 0, Verdict.Compatible, State.InvalidRange, null, null);
            Verify(P, P, 0, 0, 1, -1, Verdict.Compatible, State.InvalidRange, null, null);
            Verify(P, P, 0, 1, long.MaxValue, long.MaxValue, Verdict.Compatible, State.Overflow, null, null);
            Verify(P, P, 0, 0, long.MaxValue, long.MaxValue, Verdict.Compatible, State.Fits, 0, 0);
            Verify(null, P, 0, 0, 1, 0, Verdict.Unknown, State.Unknown, null, null);
            Verify(P, (Feature)8, 0, 0, 1, 0, Verdict.Unknown, State.Unknown, null, null);
        }

        private static void Verify(Feature? required, Feature? declared, long? arrival, long? open,
            long? close, long? service, Verdict verdict, State status, long? wait, long? slack)
        {
            var fit = CargoFit.Check(required, declared);
            var result = FerryGate.Check(required, declared, arrival, open, close, service);
            Assert.AreEqual(verdict, fit.Status);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(wait, result.WaitMinutes);
            Assert.AreEqual(slack, result.SlackMinutes);
        }
    }
}
