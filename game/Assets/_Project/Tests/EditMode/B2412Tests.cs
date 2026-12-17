using static Game.Gameplay.RailRelay;
using Feature = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2412Tests
    {
        // WORKING_VALUE: fictional companies, couplings and simulation minutes.
        static Tractor Own(string id, long available, long travel) =>
            new Tractor(id, "F", "K", available, travel);

        static Tractor[] Fleet() => new[]
        {
            Own("A", 118, 1),
            new Tractor("B", "G", "K", 0, 2),
            new Tractor("D", "F", "X", 0, 3),
            Own("C", 0, 15)
        };

        static Result Plan(Feature? declared, Tractor[] fleet, long until = 120) =>
            Select(declared, "F", "K", 100, 110, until, fleet);

        static void Check(Result result, Outcome status, string id = null,
            long? arrival = null, long? pickup = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.TractorId);
            Assert.AreEqual(arrival, result.Arrival);
            Assert.AreEqual(pickup, result.Pickup);
        }

        [Test]
        public void DeclarationGatesSelection()
        {
            Check(Plan(null, Fleet()), Outcome.Unknown);
            Check(Plan(Feature.None, Fleet()), Outcome.Incompatible);
            Check(Plan((Feature)8, Fleet()), Outcome.Unknown);
        }

        [Test]
        public void RanksEligibleArrivalsAndWaitsForTrailer()
        {
            Check(Plan(Feature.Pallets, Fleet()), Outcome.Selected, "C", 115, 115);
            Check(Plan(Feature.Pallets, new[] { Own("a", 0, 5), Own("Z", 102, 3) }), Outcome.Selected, "Z", 105, 110);
            Check(Plan(Feature.Pallets, new[] { Own("A", 0, 10) }), Outcome.Selected, "A", 110, 110);
        }

        [Test]
        public void ExcludesClosingMinuteAndEmptyFleet()
        {
            Check(Plan(Feature.Pallets, new[] { Own("A", 0, 20) }), Outcome.NoSolution);
            Check(Plan(Feature.Pallets, new Tractor[0]), Outcome.NoSolution);
        }

        [Test]
        public void RejectsInvalidScenarios()
        {
            Check(Plan(Feature.Pallets, new[] { Own("A", 0, -1) }), Outcome.InvalidInput);
            Check(Plan(Feature.Pallets, new[] { Own("A", long.MaxValue, 1) }), Outcome.InvalidInput);
            Check(Plan(Feature.Pallets, new[] { Own("A", 0, 1), Own("A", 1, 0) }), Outcome.InvalidInput);
            Check(Plan(Feature.Pallets, Fleet(), 110), Outcome.InvalidInput);
        }
    }
}
