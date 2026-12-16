using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Status = Game.Gameplay.GateReturnLookup.Status;

namespace Game.Tests.EditMode
{
    public sealed class B1514Tests
    {
        // WORKING_VALUE: each key encodes region, company and gate. XXX is absent.
        static GateWaypoint[] Plan(string keys)
        {
            if (keys == null) return null;
            var directory = new CompanyDirectory(CompanyDirectory.Schema,
                new[] { "RFA", "rFA", "RfA", "RFa" }.Select(k =>
                    new CompanyDirectory.Gate(k[..1], k[1..2], k[2..], null, 0, 0, 0)));
            return keys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(k =>
            {
                bool found = GateWaypoint.TryCreate(directory, k[..1], k[1..2], k[2..], out var point);
                Assert.That(found, Is.EqualTo(k != "XXX"));
                return point;
            }).ToArray();
        }

        [TestCase("RFA rFA RfA RFa RFA", 0, 3, 2, true, "a")]
        [TestCase("XXX RFA RFA XXX", 1, 2, 0, false, "A")]
        public void FirstReturnUsesExactKeys(string keys, int start, int index, int between,
            bool changed, string gate)
        {
            var plan = Plan(keys);
            var before = plan.ToArray();
            var result = GateReturnLookup.FindNext(plan, start);
            Assert.That(result.State, Is.EqualTo(Status.Found));
            Assert.That(result.Index, Is.EqualTo(index));
            Assert.That(result.StopsBetween, Is.EqualTo(between));
            Assert.That(result.GateChanged, Is.EqualTo(changed));
            Assert.That(result.GateId, Is.EqualTo(gate));
            Assert.That(plan, Is.EqualTo(before));
        }

        [TestCase("RFA RFA", 1, Status.EndOfPlan)]
        [TestCase("RFA XXX RFa", 0, Status.Gap)]
        [TestCase("RFA rFA", 0, Status.EndOfPlan)]
        [TestCase("XXX", 0, Status.Gap)]
        [TestCase("RFA", -1, Status.InvalidIndex)]
        [TestCase("RFA", 1, Status.InvalidIndex)]
        [TestCase("", 0, Status.InvalidIndex)]
        [TestCase(null, 0, Status.InvalidPlan)]
        public void NoVisitDetailsWithoutCertainReturn(string keys, int start, Status expected)
        {
            var plan = Plan(keys);
            var before = plan?.ToArray();
            var result = GateReturnLookup.FindNext(plan, start);
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.Index, Is.Null);
            Assert.That(result.StopsBetween, Is.Null);
            Assert.That(result.GateChanged, Is.Null);
            Assert.That(result.GateId, Is.Null);
            Assert.That(plan, Is.EqualTo(before));
        }
    }
}
