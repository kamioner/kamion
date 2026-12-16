using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class B1401Tests
    {
        // WORKING_VALUE: synthetic loads and declarations.
        const Feature Cold = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void PalletTrailerLacksCoolingOnlyOnReturn()
        {
            var trip = TrailerRoundTrip.Check(Feature.Pallets, Cold, Feature.Pallets);
            Assert.AreEqual(Verdict.Incompatible, trip.Status);
            Assert.AreEqual(Verdict.Compatible, trip.Outbound.Status);
            Assert.IsEmpty(trip.Outbound.Missing);
            Assert.AreEqual(Verdict.Incompatible, trip.Inbound.Status);
            CollectionAssert.AreEqual(new[] { Feature.Refrigeration }, trip.Inbound.Missing);
        }

        [Test]
        public void PreservesBothLegsAndInputsWithRefusalBeforeUnknown()
        {
            Feature?[] values = { null, Feature.None, Feature.Pallets, Feature.Refrigeration,
                Cold, Feature.LooseBulk, (Feature)5, (Feature)6, (Feature)7, (Feature)8, (Feature)9 };
            var snapshot = values.ToArray();
            foreach (var a in values)
            foreach (var b in values)
            foreach (var d in values)
            {
                var first = CargoFit.Check(a, d);
                var second = CargoFit.Check(b, d);
                var statuses = new[] { first.Status, second.Status };
                var expected = statuses.Contains(Verdict.Incompatible) ? Verdict.Incompatible :
                    statuses.Contains(Verdict.Unknown) ? Verdict.Unknown : Verdict.Compatible;
                var trip = TrailerRoundTrip.Check(a, b, d);
                string context = $"({a}, {b}, {d})";
                Assert.AreEqual(expected, trip.Status, context);
                Assert.AreEqual(first.Status, trip.Outbound.Status, context);
                Assert.AreEqual(second.Status, trip.Inbound.Status, context);
                CollectionAssert.AreEqual(first.Missing, trip.Outbound.Missing, context);
                CollectionAssert.AreEqual(second.Missing, trip.Inbound.Missing, context);
            }
            CollectionAssert.AreEqual(snapshot, values);
        }
    }
}
