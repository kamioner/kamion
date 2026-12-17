using System;
using NUnit.Framework;
using static Game.Gameplay.BulkRouteCap;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1811Tests
    {
        // WORKING_VALUE, kg
        const F Bulk = F.LooseBulk;

        [Test]
        public void DeclarationGatesEvaluation()
        {
            Assert.That(Evaluate(null, 10000, 6000, Route()).Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(Evaluate(F.None, 10000, 6000, Route()).Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(Evaluate((F)8, 0, -1, null).Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(Evaluate(F.None, 0, -1, null).Outcome, Is.EqualTo(Status.Incompatible));
        }

        static (string, long, long)[] Route() => new (string, long, long)[]
        {
            ("A", 16000, 0), ("B", 12000, -4000), ("b", 14000, 3000), ("C", 16000, 2000)
        };

        [Test]
        public void ReloadCausesFirstBreachBeforePeak()
        {
            var route = Route();
            var result = Evaluate(Bulk, 10000, 6000, route);
            Assert.That(result.Outcome, Is.EqualTo(Status.Exceeded));
            var first = result.First.Value;
            Assert.That(first.Index, Is.EqualTo(2));
            Assert.That(StringComparer.Ordinal.Equals(first.Id, "b"), Is.True);
            Assert.That(first.LimitKg, Is.EqualTo(14000));
            Assert.That(first.ExcessKg, Is.EqualTo(1000));
            Assert.That(result.PeakGrossKg, Is.EqualTo(17000));
            CollectionAssert.AreEqual(Route(), route);
        }

        [Test]
        public void DeliveryBeforeEntryAllowsEquality()
        {
            var route = Route();
            var result = Evaluate(Bulk, 10000, 6000, new[] { route[0], route[1] });
            Assert.That(result.Outcome, Is.EqualTo(Status.WithinLimits));
            Assert.That(result.First, Is.Null);
            Assert.That(result.PeakGrossKg, Is.EqualTo(16000));
            Assert.That(Evaluate(Bulk, 10000, 6000, new[] { route[1] }).PeakGrossKg, Is.EqualTo(12000));
            Assert.That(Evaluate(Bulk, 1, 0, new[] { ("A", long.MaxValue, long.MaxValue - 1) }).PeakGrossKg,
                Is.EqualTo(long.MaxValue));
        }

        [Test]
        public void InvalidRouteDiscardsEvenEarlierBreach()
        {
            void Reject(long tare, long cargo, params (string, long, long)[] legs)
            {
                var r = Evaluate(Bulk, tare, cargo, legs);
                Assert.That(r.Outcome, Is.EqualTo(Status.InvalidInput));
                Assert.That(r.First, Is.Null);
                Assert.That(r.PeakGrossKg, Is.Null);
            }

            Reject(1, long.MaxValue, Route());
            Reject(1, 0, null);
            Reject(1, 0);
            Reject(0, 0, Route());
            Reject(1, -1, Route());
            Reject(1, 0, (" ", 1, 0));
            Reject(1, 0, ("A", 0, 0));
            Reject(1, 1, ("A", 1, 0), ("A", 1, -2));
            Reject(1, 1, ("A", 1, long.MinValue));
            Reject(1, 0, ("A", 1, long.MaxValue));
        }
    }
}
