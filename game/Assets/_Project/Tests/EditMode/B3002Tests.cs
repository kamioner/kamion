using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BikeGroupBooking;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3002Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FlexibleRiderYieldsOnlyChoice()
        {
            var result = Assign(Pallets, ("A", new[] { "1", "2" }), ("B", new[] { "1" }));
            Assert.AreEqual(Outcome.Assigned, result.Status);
            Assert.AreEqual(2, result.BikesByParticipant.Count);
            Assert.AreEqual("2", result.BikesByParticipant["A"]);
            Assert.AreEqual("1", result.BikesByParticipant["B"]);
        }

        [Test]
        public void OrdinalTieIgnoresInputOrder()
        {
            var result = Assign(Pallets, ("b", new[] { "a", "Z" }), ("Z", new[] { "a", "Z" }));
            Assert.AreEqual("Z", result.BikesByParticipant["Z"]);
            Assert.AreEqual("a", result.BikesByParticipant["b"]);
        }

        [Test]
        public void NoPartialAssignment()
        {
            var result = Assign(Pallets, ("A", new[] { "1", "1" }), ("B", new[] { "1" }));
            Assert.AreEqual(Outcome.NoFullMatch, result.Status);
            Assert.IsNull(result.BikesByParticipant);
            Assert.AreEqual(Outcome.NoFullMatch, Assign(Pallets, ("A", new string[0])).Status);
        }

        [Test]
        public void RejectsMalformedGroup()
        {
            Assert.AreEqual(Outcome.InvalidInput, Assign(Pallets, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Assign(Pallets, (" ", new[] { "1" })).Status);
            Assert.AreEqual(Outcome.InvalidInput, Assign(Pallets, ("A", new[] { "" })).Status);
            Assert.AreEqual(Outcome.InvalidInput, Assign(Pallets, ("A", null)).Status);
            Assert.AreEqual(Outcome.InvalidInput,
                Assign(Pallets, ("A", new[] { "1" }), ("A", new[] { "2" })).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Assign(null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Assign(CargoFit.Feature.None, null).Status);
        }
    }
}
