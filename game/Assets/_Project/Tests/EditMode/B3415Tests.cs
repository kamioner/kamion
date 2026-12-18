using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritShiftStock;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic scenario quantities and simulation minutes.
    public sealed class B3415Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly (string, long, long)[] One = { ("A", 4, 10) };
        static readonly (string, string, long, Kind, long)[] Empty = { };

        [Test]
        public void DeliveryPrecedesIssueAndIdleDepotKeepsOpening()
        {
            (string, long, long)[] depots = { ("a", 15, 10), ("Z", 4, 10) };
            (string, string, long, Kind, long)[] moves = {
                ("a", "Z", 10, Kind.Issue, 7), ("z", "Z", 10, Kind.Delivery, 5),
                ("old", "Z", 9, Kind.Issue, 99) };
            var result = Calculate(Bulk, 10, 20, depots, moves);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(2, result.Orders.Count);
            Assert.AreEqual(("Z", 2L, 8L), result.Orders[0]);
            Assert.AreEqual(("a", 15L, 0L), result.Orders[1]);
            Assert.AreEqual("a", moves[0].Item1);
            Assert.AreEqual("a", depots[0].Item1);
        }

        [Test]
        public void EndBelongsOnlyToNextShift()
        {
            var moves = new[] { ("m", "A", 20L, Kind.Issue, 4L) };
            Assert.AreEqual(("A", 4L, 6L), Calculate(Bulk, 10, 20, One, moves).Orders[0]);
            Assert.AreEqual(("A", 0L, 10L), Calculate(Bulk, 20, 30, One, moves).Orders[0]);
        }

        [Test]
        public void FirstShortageByMinuteThenOrdinalIdStopsOrders()
        {
            (string, string, long, Kind, long)[] moves = {
                ("B", "A", 13, Kind.Delivery, 20), ("a", "A", 12, Kind.Issue, 6),
                ("Z", "A", 12, Kind.Issue, 5), ("A", "A", 14, Kind.Issue, 99) };
            var result = Calculate(Bulk, 10, 20, One, moves);
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(("A", "Z", 12L, 1L), result.FirstShortage.Value);
            Assert.AreEqual(0, result.Orders.Count);
        }

        [Test]
        public void CargoGatePrecedesPlanning()
        {
            var unknown = Calculate(null, 10, 20, One, Empty);
            var incompatible = Calculate(CargoFit.Feature.None, 10, 20, One, Empty);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Orders.Count);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.AreEqual(0, incompatible.Orders.Count);
            Assert.AreEqual(Outcome.Unknown, Calculate((CargoFit.Feature)8, 10, 20, One, Empty).Status);
        }

        [Test]
        public void InvalidScenarioIsDistinctFromShortage()
        {
            var error = Outcome.InvalidInput;
            var move = ("m", "A", 10L, Kind.Issue, 7L);
            Assert.AreEqual(error, Calculate(Bulk, 10, 10, One, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, -1, 10, One, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, null, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, null).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, new[] { One[0], One[0] }, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, new[] { (" ", 0L, 0L) }, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, new[] { ("A", -1L, 0L) }, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, new[] { ("A", 0L, -1L) }, Empty).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, new[] { move, move }).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, new[] { ("", "A", 1L, Kind.Issue, 1L) }).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, new[] { ("m", "B", 1L, Kind.Issue, 1L) }).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, new[] { ("m", "A", -1L, Kind.Issue, 1L) }).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, new[] { ("m", "A", 1L, Kind.Issue, -1L) }).Status);
            Assert.AreEqual(error, Calculate(Bulk, 0, 20, One, new[] { ("m", "A", 1L, (Kind)9, 1L) }).Status);
        }

        [Test]
        public void OverflowIsRejectedBeforeWrapping()
        {
            var moves = new[] { ("m", "A", 10L, Kind.Delivery, long.MaxValue) };
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, 10, 20, One, moves).Status);
            var zero = new[] { ("A", 0L, 0L) };
            Assert.AreEqual(("A", long.MaxValue, 0L), Calculate(Bulk, 10, 20, zero, moves).Orders[0]);
        }
    }
}
