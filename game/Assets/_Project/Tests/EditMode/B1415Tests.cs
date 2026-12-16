using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1415Tests
    {
        static BackhaulIndex Route() => new BackhaulIndex(new[]
        {
            ("A", "D", "B", true), ("B", "D", "B", true),
            ("C", "D", "B", true), ("X", "D", "B", false)
        });

        [Test]
        public void ExactDeadlineIsUrgentAndInputsStayIntact()
        {
            var index = Route();
            var times = new[] { ("A", 114d, 15d), ("B", 115d, 15d), ("C", 130d, 15d) };
            var before = times.Clone();
            var result = new BackhaulDepartureSlack(index, "D", "B", 100, times);

            Assert.That(result.Slacks, Is.EqualTo(new[] { ("A", -1d), ("B", 0d), ("C", 15d) }));
            Assert.That(result.MostUrgent, Is.EqualTo(("B", 0d)));
            Assert.That(result.LateIds, Is.EqualTo(new[] { "A" }));
            Assert.That(result.UnknownIds, Is.Empty);
            Assert.That(times, Is.EqualTo(before));
            Assert.That(index.Find("D", "B"), Is.EqualTo(new[] { "A", "B", "C" }));
        }

        [Test]
        public void MidnightTieUsesFindOrderAndSkipsLockedOffer()
        {
            var result = new BackhaulDepartureSlack(Route(), "D", "B", 86399, new[]
            {
                ("C", 86405d, 4d), ("a", 86400d, 1d),
                ("B", 86404d, 3d), ("X", 86400d, 1d)
            });

            Assert.That(result.UnknownIds, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Slacks, Is.EqualTo(new[] { ("B", 2d), ("C", 2d) }));
            Assert.That(result.MostUrgent, Is.EqualTo(("B", 2d)));
            Assert.That(result.LateIds, Is.Empty);
        }

        [Test]
        public void EmptyRouteAndAllLateHaveNoUrgentOffer()
        {
            var index = Route();
            var times = new[] { ("A", 114d, 15d), ("B", 115d, 15d), ("C", 130d, 15d) };
            var empty = new BackhaulDepartureSlack(index, "B", "D", 100, times);
            Assert.That(empty.MostUrgent, Is.Null);
            Assert.That(empty.Slacks, Is.Empty);
            Assert.That(empty.UnknownIds, Is.Empty);
            Assert.That(empty.LateIds, Is.Empty);

            var late = new BackhaulDepartureSlack(index, "D", "B", 131, times);
            Assert.That(late.MostUrgent, Is.Null);
            Assert.That(late.LateIds, Is.EqualTo(new[] { "A", "B", "C" }));
        }
    }
}
