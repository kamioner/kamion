using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DomeKit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny zestaw szkolny i stany magazynu.
    public class B6603Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Station Need(string id, string type, int count) =>
            new Station(id, new[] { new Requirement(type, count) });

        [Test]
        public void SharedDemandExcludesBrokenProjectorAndKeepsOtherReserve()
        {
            var stations = new[] { Need("B", "projektor", 2), Need("A", "projektor", 1) };
            var stock = new[]
            {
                new Module("p2", "projektor", false), new Module("p1", "projektor", true),
                new Module("k2", "kopula", true), new Module("k1", "kopula", true)
            };
            var (status, result) = DomeKit.Check(Pallets, stations, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.IsFalse(result.Complete);
            Assert.AreEqual(1, result.Deficits.Count);
            Assert.AreEqual(new Requirement("projektor", 2), result.Deficits[0]);
            Assert.AreEqual(1, result.Reserve.Count);
            Assert.AreEqual(new Requirement("kopula", 2), result.Reserve[0]);

            var repeat = DomeKit.Check(Pallets, stations, stock).Result;
            CollectionAssert.AreEqual(result.Deficits, repeat.Deficits);
            CollectionAssert.AreEqual(result.Reserve, repeat.Reserve);
            Assert.AreEqual("B", stations[0].Id);
            Assert.AreEqual(2, stations[0].Needs[0].Count);
            Assert.AreEqual("p2", stock[0].Id);
            Assert.IsFalse(stock[0].Working);
        }

        [Test]
        public void ExactAndSurplus()
        {
            var station = new Station("s", new[] { new Requirement("k", 1), new Requirement("p", 1) });
            var stock = new[] { new Module("1", "p", true), new Module("2", "k", true),
                new Module("3", "p", true) };
            var result = DomeKit.Check(Pallets | CargoFit.Feature.Refrigeration, new[] { station }, stock).Result;
            Assert.IsTrue(result.Complete);
            Assert.AreEqual(0, result.Deficits.Count);
            Assert.AreEqual(1, result.Reserve.Count);
            Assert.AreEqual(new Requirement("p", 1), result.Reserve[0]);
        }

        [Test]
        public void OrdinalBothWays()
        {
            var result = DomeKit.Check(Pallets, new[] { Need("b", "a", 1), Need("B", "Z", int.MaxValue) },
                new[] { new Module("m", "c", true), new Module("M", "X", true) }).Result;
            Assert.AreEqual(new Requirement("Z", int.MaxValue), result.Deficits[0]);
            Assert.AreEqual("a", result.Deficits[1].TypeId);
            Assert.AreEqual("X", result.Reserve[0].TypeId);
            Assert.AreEqual("c", result.Reserve[1].TypeId);
        }

        [Test]
        public void GatePrecedesCalculation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)128 | Pallets, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckBlocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var blocked = DomeKit.Check(declared, null, null);
            Assert.AreEqual(expected, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void MissingLists()
        {
            Assert.Throws<ArgumentNullException>(() => DomeKit.Check(Pallets, null, Array.Empty<Module>()));
            Assert.Throws<ArgumentNullException>(() => DomeKit.Check(Pallets, Array.Empty<Station>(), null));
            InvalidStation(new Station("s", null));
        }

        private static void InvalidStation(params Station[] stations) =>
            Assert.Throws<ArgumentException>(() => DomeKit.Check(Pallets, stations, Array.Empty<Module>()));

        [Test]
        public void StationDefinitions()
        {
            InvalidStation(Need(null, "p", 1));
            InvalidStation(Need("s", " ", 1));
            InvalidStation(Need("s", "p", 1), Need("s", "k", 1));
            InvalidStation(new Station("s", new[] { new Requirement("p", 1), new Requirement("p", 2) }));
        }

        [Test]
        public void InventoryDefinitionsIncludeDamagedUnits()
        {
            var stations = Array.Empty<Station>();
            Assert.Throws<ArgumentException>(() => DomeKit.Check(Pallets, stations,
                new[] { new Module("", "p", true) }));
            Assert.Throws<ArgumentException>(() => DomeKit.Check(Pallets, stations,
                new[] { new Module("m", " p", false) }));
            Assert.Throws<ArgumentException>(() => DomeKit.Check(Pallets, stations,
                new[] { new Module("m", "p", false), new Module("m", "k", true) }));
        }

        [Test]
        public void CountBounds()
        {
            var empty = Array.Empty<Module>();
            foreach (int count in new[] { 0, -1 })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    DomeKit.Check(Pallets, new[] { Need("s", "p", count) }, empty));
            Assert.Throws<OverflowException>(() => DomeKit.Check(Pallets,
                new[] { Need("s", "p", int.MaxValue), Need("t", "p", 1) }, empty));
        }
    }
}
