using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageTourBay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions and times.
    public class B3208Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Period Visit = new Period(60, 90);
        private static readonly Period[] Free = Array.Empty<Period>();

        private static void Expect(Status expected,
            (Status Outcome, string BayId, long RollMm, long SpareMm) actual,
            string id = null, long roll = 0, long spare = 0)
        {
            Assert.AreEqual((expected, id, roll, spare), actual);
        }

        [Test]
        public void AdjacentBookingsAllowShortestAvailableRoute()
        {
            var bookings = new[] { new Period(90, 100), new Period(30, 60) };
            var bays = new[]
            {
                new Bay("near", 9999, 100, Free),
                new Bay("busy", 11000, 200, new[] { new Period(59, 61) }),
                new Bay("far", 12000, 7000, Free),
                new Bay("door", 10500, 3000, bookings)
            };
            Expect(Status.Success, Plan(Pallets, 8000, 2000, Visit, bays), "door", 3000, 500);
            Assert.AreEqual("near", bays[0].Id);
            Assert.AreEqual(90L, bookings[0].Start);
        }

        [Test]
        public void OrdinalTieAllowsExactLength()
        {
            var a = new Bay("a", 12000, 0, Free);
            var z = new Bay("Z", 10000, 0, Free);
            Expect(Status.Success, Plan(Pallets, 8000, 2000, Visit, new[] { a, z }), "Z");
            Expect(Status.Success, Plan(Pallets, 8000, 2000, Visit, new[] { z, a }), "Z");
        }

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Expect(Status.Unknown, Plan(null, -1, 0, default, null));
            Expect(Status.Incompatible, Plan(CargoFit.Feature.None, -1, 0, default, null));
        }

        [Test]
        public void NoAvailableBay()
        {
            Expect(Status.Infeasible, Plan(Pallets, 8000, 2000, Visit, Array.Empty<Bay>()));
            Expect(Status.Infeasible, Plan(Pallets, 8000, 2000, Visit, new[]
            {
                new Bay("short", 9999, 0, Free),
                new Bay("busy", 10000, 0, new[] { new Period(89, 92) })
            }));
        }

        [Test]
        public void RejectsInvalidRequestAndOverflow()
        {
            var bays = new[] { new Bay("A", long.MaxValue, 0, Free) };
            Expect(Status.InvalidData, Plan(Pallets, long.MaxValue, 1, Visit, bays));
            Expect(Status.Success, Plan(Pallets, long.MaxValue - 1, 1, Visit, bays), "A");
            Expect(Status.InvalidData, Plan(Pallets, 1, -1, Visit, bays));
            Expect(Status.InvalidData, Plan(Pallets, -1, 1, Visit, bays));
            Expect(Status.InvalidData, Plan(Pallets, 1, 1, new Period(90, 60), bays));
            Expect(Status.InvalidData, Plan(Pallets, 1, 1, new Period(60, 60), bays));
            Expect(Status.InvalidData, Plan(Pallets, 1, 1, Visit, null));
        }

        [Test]
        public void ValidatesEvenRejectedBaysAndLaterBookings()
        {
            var valid = new Bay("A", 10000, 0, Free);
            foreach (var invalid in new[]
            {
                valid, new Bay(" ", 1, 0, Free), new Bay("", 1, 0, Free),
                new Bay("B", -1, 0, Free), new Bay("B", 1, -1, Free),
                new Bay("B", 1, 0, null),
                new Bay("B", 1, 0, new[] { Visit, new Period(3, 2) }),
                new Bay("B", 1, 0, new[] { new Period(-1, 2) })
            })
                Expect(Status.InvalidData, Plan(Pallets, 8000, 2000, Visit, new[] { valid, invalid }));
        }
    }
}
