using Game.Gameplay;
using NUnit.Framework;
using Pallet = Game.Gameplay.DairyRows.Pallet;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture IDs, routes and equipment declarations.
    public class B2604Tests
    {
        const Feature Full = Feature.Pallets | Feature.Refrigeration;
        static readonly string[] Route = { "A", "B", "C" };

        static Pallet[] Load() => new[]
        {
            new Pallet("a", "A"), new Pallet("z", "C"), new Pallet("b", "B"),
            new Pallet("c", "C"), new Pallet("B", "B"), new Pallet("tail", "C")
        };

        [Test]
        public void SecondStopNeedsBothForeignPalletsInDoorOrder()
        {
            var load = Load();
            var result = DairyRows.Check(load, Route, Full);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(DairyRows.Outcome.Blocked));
            Assert.That(result.StopNumber, Is.EqualTo(2));
            Assert.That(result.StoreId, Is.EqualTo("B"));
            Assert.That(result.BlockerIds, Is.EqualTo(new[] { "z", "c" }));
            Assert.That(load, Is.EqualTo(Load()));
        }

        [Test]
        public void OrderedLoadIsClear()
        {
            var result = DairyRows.Check(new[] { new Pallet("a", "A"), new Pallet("b", "B"),
                new Pallet("c", "C") }, Route, Full);
            Assert.That(result.Status, Is.EqualTo(DairyRows.Outcome.Clear));
            Assert.That(result.StopNumber, Is.Null);
            Assert.That(result.StoreId, Is.Null);
            Assert.That(result.BlockerIds, Is.Empty);
        }

        [Test]
        public void RejectsInvalidManifestBeforeReportingBlockage()
        {
            var load = Load();
            load[5] = new Pallet("a", "C");
            Assert.That(DairyRows.Check(load, Route, Full).Status, Is.EqualTo(DairyRows.Outcome.InvalidInput));
            Assert.That(DairyRows.Check(Load(), new[] { "A", "B", "B" }, Full).Status, Is.EqualTo(DairyRows.Outcome.InvalidInput));
            Assert.That(DairyRows.Check(Load(), new[] { "A", "B" }, Full).Status, Is.EqualTo(DairyRows.Outcome.InvalidInput));
            Assert.That(DairyRows.Check(null, Route, Full).Status, Is.EqualTo(DairyRows.Outcome.InvalidInput));
        }

        [Test]
        public void RequiresKnownAndCompleteEquipment()
        {
            var unknown = DairyRows.Check(Load(), Route, null);
            Assert.That(unknown.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Status, Is.EqualTo(DairyRows.Outcome.NotChecked));
            Assert.That(unknown.BlockerIds, Is.Empty);
            var dry = DairyRows.Check(Load(), Route, Feature.Pallets);
            Assert.That(dry.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(dry.Status, Is.EqualTo(DairyRows.Outcome.NotChecked));
            Assert.That(dry.BlockerIds, Is.Empty);
        }
    }
}
