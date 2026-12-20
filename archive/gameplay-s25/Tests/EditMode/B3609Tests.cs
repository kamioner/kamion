using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CableReelSealCustody;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B3609Tests
    {
        // WORKING_VALUE
        static Entry Open(string seal) => new Entry(Operation.Open, seal);
        static Entry Close(string seal) => new Entry(Operation.Close, seal);
        static Entry Issue(int meters) => new Entry(Operation.Issue, meters: meters);

        [Test]
        public void Initial()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] {  });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual("A", result.Current.Value.ActiveSeal);
            Assert.AreEqual(false, result.Current.Value.IsOpen);
        }

        [Test]
        public void Complete()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Issue(4), Issue(6), Close("B") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.AreEqual(0, result.Current.Value.RemainingMeters);
            Assert.AreEqual("B", result.Current.Value.ActiveSeal);
            Assert.AreEqual(false, result.Current.Value.IsOpen);
        }

        [Test]
        public void FirstSealReused()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Close("B"), Open("B"), Issue(3), Close("C"), Open("C"), Close("A"), Issue(1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(6, result.Index);
            Assert.AreEqual(7, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void LastSealReused()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Close("B"), Open("B"), Close("B") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(3, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void Ordinal()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("a") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(0, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual("A", result.Current.Value.ActiveSeal);
            Assert.AreEqual(false, result.Current.Value.IsOpen);
        }

        [Test]
        public void ClosedIssue()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Issue(1), new Entry((Operation)99) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(0, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual("A", result.Current.Value.ActiveSeal);
            Assert.AreEqual(false, result.Current.Value.IsOpen);
        }

        [Test]
        public void DoubleOpen()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Open("A") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(1, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void ClosedClose()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Close("B") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(0, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual("A", result.Current.Value.ActiveSeal);
            Assert.AreEqual(false, result.Current.Value.IsOpen);
        }

        [Test]
        public void Insufficient()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Issue(9), Issue(2) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Refused, result.Status);
            Assert.AreEqual(2, result.Index);
            Assert.AreEqual(1, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void Zero()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Issue(0) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(1, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void Negative()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Issue(-1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(1, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void EmptySeal()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { Open("A"), Close("") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(1, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void BadKind()
        {
            var result = Replay(Feature.Pallets, "A", 10, new Entry[] { new Entry((Operation)99) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Index);
            Assert.AreEqual(10, result.Current.Value.RemainingMeters);
            Assert.AreEqual("A", result.Current.Value.ActiveSeal);
            Assert.AreEqual(false, result.Current.Value.IsOpen);
        }

        [Test]
        public void Max()
        {
            var result = Replay(Feature.Pallets, "A", int.MaxValue, new Entry[] { Open("A"), Issue(2147483647) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.AreEqual(0, result.Current.Value.RemainingMeters);
            Assert.AreEqual(null, result.Current.Value.ActiveSeal);
            Assert.AreEqual(true, result.Current.Value.IsOpen);
        }

        [Test]
        public void BadLength()
        {
            var result = Replay(Feature.Pallets, "A", -1, new Entry[] {  });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.IsNull(result.Current);
        }

        [Test]
        public void BadInitial()
        {
            var result = Replay(Feature.Pallets, " ", 10, new Entry[] {  });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.IsNull(result.Current);
        }

        [Test]
        public void Missing()
        {
            var result = Replay(Feature.Pallets, "A", 10, null);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.IsNull(result.Current);
        }

        [Test]
        public void Unknown()
        {
            var result = Replay(null, null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.IsNull(result.Current);
        }

        [Test]
        public void Incompatible()
        {
            var result = Replay(Feature.None, null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.AreEqual(-1, result.Index);
            Assert.IsNull(result.Current);
        }
    }
}
