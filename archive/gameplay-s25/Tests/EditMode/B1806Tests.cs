using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.BulkLoaderQueue;

namespace Game.Tests.EditMode
{
    // Dane scenariuszy: WORKING_VALUE.
    public class B1806Tests
    {
        [Test]
        public void DeclarationGate()
        {
            foreach (var value in new F?[] { null, F.None, (F)128 })
            {
                var blocked = Plan(value, null, null);
                Assert.IsTrue(blocked.Status == (value == F.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
                Assert.IsTrue(blocked.Assignments.Count == 0 && blocked.UnsupportedIds.Count == 0);
            }
        }

        [Test]
        public void FifoAndBusyStations()
        {
            var stations = new[] { new Station("b", 20, new[] { "piasek" }), new Station("A", 20, new[] { "piasek" }) };
            var requests = new[]
            {
                new Request("c", "piasek", 12, 3), new Request("b", "piasek", 10, 4),
                new Request("X", "żwir", 9, 2), new Request("A", "piasek", 10, 8)
            };
            var plan = Plan(F.LooseBulk, stations, requests);
            Assert.IsTrue(plan.Status == CargoFit.Verdict.Compatible);
            Assert.IsTrue(plan.UnsupportedIds.Count == 1 && plan.UnsupportedIds[0] == "X");
            var rows = plan.Assignments;
            Assert.IsTrue(rows.Count == 3);
            Assert.IsTrue(rows[0].RequestId == "A" && rows[0].StationId == "A" && rows[0].StartSeconds == 20 && rows[0].EndSeconds == 28);
            Assert.IsTrue(rows[1].RequestId == "b" && rows[1].StationId == "b" && rows[1].StartSeconds == 20 && rows[1].EndSeconds == 24);
            Assert.IsTrue(rows[2].RequestId == "c" && rows[2].StationId == "b" && rows[2].StartSeconds == 24 && rows[2].EndSeconds == 27);
            Assert.IsTrue(rows[0].WaitSeconds == 10 && rows[1].WaitSeconds == 10 && rows[2].WaitSeconds == 12);
            Assert.IsTrue(requests[0].Id == "c" && stations[0].Id == "b" && stations[0].FreeFromSeconds == 20);
        }

        [Test]
        public void OrdinalAndSharedAvailability()
        {
            var stations = new[] { new Station("a", 0, new[] { "p" }), new Station("Z", 5, new[] { "p", "q" }) };
            var requests = new[] { new Request("a", "q", 10, 1), new Request("Z", "p", 10, 2) };
            var plan = Plan(F.LooseBulk | F.Pallets, stations, requests);
            Assert.IsTrue(plan.Assignments[0].RequestId == "Z" && plan.Assignments[0].StationId == "Z");
            Assert.IsTrue(plan.Assignments[1].StartSeconds == 12);
            var skipped = Plan(F.LooseBulk, Array.Empty<Station>(), requests);
            Assert.IsTrue(skipped.UnsupportedIds.Count == 2 && skipped.UnsupportedIds[0] == "Z" && skipped.UnsupportedIds[1] == "a");
        }

        [Test]
        public void InvalidAndOverflow()
        {
            var station = new Station("s", 0, new[] { "p" });
            var stations = new[] { station };
            var request = new Request("r", "p", long.MaxValue - 1, 1);
            Assert.IsTrue(Plan(F.LooseBulk, stations, new[] { request }).Assignments[0].EndSeconds == long.MaxValue);
            Assert.Throws<OverflowException>(() => Plan(F.LooseBulk, stations, new[] { new Request("r", "p", long.MaxValue, 1) }));
            Assert.Throws<ArgumentNullException>(() => Plan(F.LooseBulk, stations, null));
            Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, new[] { station, station }, new[] { request }));
            Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, stations, new[] { request, request }));
            Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, stations, new[] { new Request("r", "p", 0, 0) }));
            Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, stations, new[] { new Request("r", "p", -1, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, new[] { default(Station) }, new[] { request }));
        }
    }
}
