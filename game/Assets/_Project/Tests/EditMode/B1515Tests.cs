using System;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

namespace Game.Tests.EditMode
{
    public sealed class B1515Tests
    {
        // WORKING_VALUE: synthetic coordinates in metres.
        static GateWaypoint[] Sample(params Gate[] gates)
        {
            var directory = new CompanyDirectory(CompanyDirectory.Schema, gates);
            return Array.ConvertAll(gates, g =>
            {
                Assert.IsTrue(GateWaypoint.TryCreate(directory, g.RegionId, g.CompanyId, g.GateId, out var point));
                return point;
            });
        }

        [Test]
        public void MatchesByKeyAndSeparatesVerticalMovement()
        {
            var before = Sample(new Gate("r","c","A","",10,20,7), new Gate("r","c","B","",1,2,3),
                new Gate("r","c","C","",0,0,0));
            var after = Sample(new Gate("r","c","c","",0,0,0), new Gate("r","c","B","",1,2,5),
                new Gate("r","c","A","",7,24,6));

            var result = GatePositionRevision.Compare(before, after);
            Assert.AreEqual(2, result.Common.Count);
            var a = result.Common[0];
            Assert.AreSame(before[0], a.Before);
            Assert.AreSame(after[2], a.After);
            Assert.AreEqual(-3d, a.East);
            Assert.AreEqual(4d, a.North);
            Assert.AreEqual(5d, a.HorizontalDistance);
            Assert.AreEqual(-1d, a.Height);
            Assert.AreEqual(0d, result.Common[1].HorizontalDistance);
            Assert.AreEqual(2d, result.Common[1].Height);
            Assert.AreEqual("A", before[0].GateId);
            Assert.AreEqual("c", after[0].GateId);
            CollectionAssert.AreEqual(new[] { before[2] }, result.Removed);
            CollectionAssert.AreEqual(new[] { after[0] }, result.Added);
        }

        [Test]
        public void RegionAndCompanyAreOrdinal()
        {
            var before = Sample(new Gate("r","c","A","",10,20,7));
            var after = Sample(new Gate("R","c","A","",10,20,7), new Gate("r","C","A","",10,20,7));
            var result = GatePositionRevision.Compare(before, after);
            Assert.IsEmpty(result.Common);
            CollectionAssert.AreEqual(after, result.Added);
            CollectionAssert.AreEqual(before, result.Removed);
        }

        [Test]
        public void EmptyIsValidButMissingOrDuplicateIsInvalid()
        {
            var empty = Array.Empty<GateWaypoint>();
            Assert.IsEmpty(GatePositionRevision.Compare(empty, empty).Common);
            var point = Sample(new Gate("r","c","A","",0,0,0))[0];
            var duplicate = new[] { point, point };
            Assert.Throws<ArgumentException>(() => GatePositionRevision.Compare(duplicate, empty));
            Assert.Throws<ArgumentException>(() => GatePositionRevision.Compare(empty, duplicate));
            Assert.Throws<ArgumentNullException>(() => GatePositionRevision.Compare(null, empty));
            Assert.Throws<ArgumentException>(() => GatePositionRevision.Compare(empty, new GateWaypoint[] { null }));
        }

        [Test]
        public void RejectsOverflowOfFinitePositions()
        {
            var min = Sample(new Gate("r","c","A","",-double.MaxValue,0,0));
            var max = Sample(new Gate("r","c","A","",double.MaxValue,0,0));
            Assert.Throws<OverflowException>(() => GatePositionRevision.Compare(min, max));
        }
    }
}
