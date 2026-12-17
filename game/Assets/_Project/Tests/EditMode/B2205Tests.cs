using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.FerryQueue;

namespace Game.Tests.EditMode
{
    public class B2205Tests
    {
        // WORKING_VALUE
        private const Feature P = Feature.Pallets;
        private static readonly Gate[] mixed = { new Gate("B", true, 104), new Gate("A", true, 90), new Gate("0", false, 0) };
        private static readonly Gate[] closed = { new Gate("A", false, null) };
        private static readonly Gate[] tie = { new Gate("a", true, 0), new Gate("Z", true, 50) };
        private static readonly Gate[] single = { new Gate("A", true, 0) };
        private static readonly Gate[] duplicate = { single[0], single[0] };
        private static readonly Gate[] missing = { new Gate("A", true, null) };
        private static readonly Gate[] bad = { new Gate("A", true, -1) };
        private static readonly Gate[] later = { mixed[0] };

        private static void Check(Result result, Status expected, string id = null, long? start = null, long? wait = null)
        {
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(id, result.GateId);
            Assert.AreEqual(start, result.StartMinute);
            Assert.AreEqual(wait, result.WaitMinutes);
        }

        [Test]
        public void Fifo() =>
            Check(Estimate(P, P, 100, mixed, new long?[] { 8, 2, 4 }), Status.Scheduled, "A", 108, 8);

        [Test]
        public void Empty() =>
            Check(Estimate(P, P, 100, mixed, System.Array.Empty<long?>()), Status.Scheduled, "A", 100, 0);

        [Test]
        public void Closed() =>
            Check(Estimate(P, P, 100, closed, new long?[] { 2 }), Status.NoOpenGate);

        [Test]
        public void MissingDeclaration() =>
            Check(Estimate(P, null, 100, mixed, System.Array.Empty<long?>()), Status.Unknown);

        [Test]
        public void EmptyDeclaration() =>
            Check(Estimate(P, Feature.None, 100, mixed, System.Array.Empty<long?>()), Status.Incompatible);

        [Test]
        public void AllFlags() =>
            Check(Estimate(P, P | Feature.Refrigeration, 100, mixed, new long?[] { 8 }), Status.Scheduled, "B", 104, 4);

        [Test]
        public void Tie() =>
            Check(Estimate(P, P, 100, tie, new long?[] { 4, 4 }), Status.Scheduled, "Z", 104, 4);

        [Test]
        public void Zero() =>
            Check(Estimate(P, P, 0, single, new long?[] { 0 }), Status.Scheduled, "A", 0, 0);

        [Test]
        public void MissingDuration() =>
            Check(Estimate(P, P, 0, single, new long?[] { null }), Status.Unknown);

        [Test]
        public void Negative() =>
            Check(Estimate(P, P, 0, single, new long?[] { -1 }), Status.Invalid);

        [Test]
        public void Overflow() =>
            Check(Estimate(P, P, long.MaxValue, single, new long?[] { 1 }), Status.Overflow);

        [Test]
        public void Max() =>
            Check(Estimate(P, P, 0, single, new long?[] { long.MaxValue }), Status.Scheduled, "A", long.MaxValue, long.MaxValue);

        [Test]
        public void MissingTime() =>
            Check(Estimate(P, P, null, single, System.Array.Empty<long?>()), Status.Unknown);

        [Test]
        public void MissingQueue() =>
            Check(Estimate(P, P, 0, single, null), Status.Unknown);

        [Test]
        public void BadTime() =>
            Check(Estimate(P, P, -1, single, System.Array.Empty<long?>()), Status.Invalid);

        [Test]
        public void Duplicate() =>
            Check(Estimate(P, P, 0, duplicate, System.Array.Empty<long?>()), Status.Invalid);

        [Test]
        public void MissingGateTime() =>
            Check(Estimate(P, P, 0, missing, System.Array.Empty<long?>()), Status.Unknown);

        [Test]
        public void BadGateTime() =>
            Check(Estimate(P, P, 0, bad, System.Array.Empty<long?>()), Status.Invalid);

        [Test]
        public void FreeLater() =>
            Check(Estimate(P, P, 100, later, System.Array.Empty<long?>()), Status.Scheduled, "B", 104, 4);

    }
}
