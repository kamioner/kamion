using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarryCover;
using Feature = Game.Gameplay.CargoFit.Feature;
// WORKING_VALUE: all route and declaration fixtures.

namespace Game.Tests.EditMode
{
    public class B2509Tests
    {
        static void Verify(Feature? declared, bool covered, Status expected, string id,
            long? meters, params Segment[] route)
        {
            var result = QuarryCover.Check(declared, covered, route);
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.FirstViolationId, Is.EqualTo(id));
            Assert.That(result.MetersFromStart, Is.EqualTo(meters));
        }

        [Test] public void Reopen()
        {
            Verify(Feature.LooseBulk, false, Status.NoSolution, "B", 150,
                new Segment("Z", 120, true, Change.Close),
                new Segment("Y", 30, true),
                new Segment("B", 50, true, Change.Open),
                new Segment("A", 10, true));
        }

        [Test] public void Covered()
        {
            Verify(Feature.LooseBulk, false, Status.Success, null, 210,
                new Segment("Z", 120, true, Change.Close),
                new Segment("Y", 30, true),
                new Segment("B", 50, true),
                new Segment("A", 10, false, Change.Open));
        }

        [Test] public void OpenPersists()
        {
            Verify(Feature.LooseBulk, true, Status.NoSolution, "b", 5,
                new Segment("B", 5, false, Change.Open),
                new Segment("b", 7, true));
        }

        [Test] public void AtOrigin()
        {
            Verify(Feature.LooseBulk, false, Status.NoSolution, "A", 0,
                new Segment("A", 1, true));
        }

        [Test] public void MaxDistance()
        {
            Verify(Feature.LooseBulk, true, Status.Success, null, long.MaxValue,
                new Segment("A", long.MaxValue, true));
        }

        [Test] public void Overflow()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                new Segment("A", long.MaxValue, true),
                new Segment("B", 1, false));
        }

        [Test] public void Zero()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                new Segment("A", 0, false));
        }

        [Test] public void Negative()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                new Segment("A", -1, false));
        }

        [Test] public void Blank()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                new Segment(" ", 1, false));
        }

        [Test] public void Duplicate()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                new Segment("A", 1, false),
                new Segment("A", 2, false));
        }

        [Test] public void BadChange()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                new Segment("A", 1, false, (Change)99));
        }

        [Test] public void Empty()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null);
        }

        [Test] public void Missing()
        {
            Verify(Feature.LooseBulk, false, Status.InvalidInput, null, null,
                null);
        }

        [Test] public void Unknown()
        {
            Verify(null, false, Status.Unknown, null, null,
                new Segment("A", 1, true));
        }

        [Test] public void None()
        {
            Verify(Feature.None, false, Status.Incompatible, null, null,
                new Segment("A", 1, true));
        }

        [Test] public void UnknownFlag()
        {
            Verify((Feature)8, false, Status.Unknown, null, null,
                new Segment("A", 1, true));
        }
    }
}
