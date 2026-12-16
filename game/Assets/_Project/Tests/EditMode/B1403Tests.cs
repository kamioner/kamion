using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1403Tests
    {
        [TestCase(Pallets, "zwykla", "brak,bit")]
        [TestCase(None, "pusta", "brak,bit")]
        [TestCase(null, null, "chlodnia,zwykla,brak,bit,pusta")]
        [TestCase((Feature)8, null, "chlodnia,zwykla,brak,bit,pusta")]
        public void SelectsEligibleTrailerAndReportsUnknowns(Feature? required, string expected, string ids)
        {
            Verify(required, expected, ids,
                ("awaria", Pallets, true), ("zajeta", Pallets, false),
                ("chlodnia", Pallets | Refrigeration, true), ("zwykla", Pallets, true),
                ("brak", null, true), ("bit", (Feature)8, true), ("pusta", None, true));
        }

        [Test]
        public void TiesKeepInputOrder()
        {
            Verify(Pallets, "first", "", ("first", Pallets | LooseBulk, true),
                ("second", Pallets | Refrigeration, true));
        }

        [Test]
        public void CountsBitsInsteadOfComparingMaskValues()
        {
            Verify(None, "one", "", ("two", Pallets | Refrigeration, true), ("one", LooseBulk, true));
        }

        [Test]
        public void SkipsFailedAndBusyBeforeCheckingDeclarations()
        {
            Verify(Pallets, null, "", ("awaria", null, true), ("busy", null, false), ("empty", None, true));
        }

        [Test]
        public void EmptyFleetHasNoReplacement()
        {
            Verify(None, null, "");
        }

        static void Verify(Feature? required, string expected, string ids,
            params (string Id, Feature? Features, bool Available)[] fleet)
        {
            var before = fleet.Clone();
            var result = CargoFallbackFleet.Select(required, "awaria", fleet);
            Assert.That(result.ReplacementId, Is.EqualTo(expected));
            Assert.That(string.Join(",", result.UnknownIds), Is.EqualTo(ids));
            Assert.That(fleet, Is.EqualTo(before));
        }
    }
}
