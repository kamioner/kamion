using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Sailing = Game.Gameplay.FerrySailing.Sailing;
using Status = Game.Gameplay.FerrySailing.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2201Tests
    {
        // WORKING_VALUE
        private const Feature P = Feature.Pallets;
        private static readonly Sailing first = new Sailing("B", "R", true, 10, 20);
        private static readonly Sailing later = new Sailing("D", "R", true, 12, 30);

        private static void Check(Feature required, Feature? declared, long? arrival,
            Sailing[] schedule, Status expected, string id)
        {
            var result = FerrySailing.Select(required, declared, "R", arrival, schedule);
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.Selected?.Id, Is.EqualTo(id));
            Assert.That(result.Selected.HasValue, Is.EqualTo(id != null));
        }

        [Test]
        public void CancelledFirst()
        {
            Check(P, P, 10, new[] { new Sailing("A", "R", false, 10, 11), later, first }, Status.Found, "B");
        }

        [Test]
        public void ExactClose()
        {
            Check(P, P, 10, new[] { first }, Status.Found, "B");
        }

        [Test]
        public void TooLate()
        {
            Check(P, P, 11, new[] { first }, Status.NoConnection, null);
        }

        [Test]
        public void OtherRoute()
        {
            Check(P, P, 10, new[] { new Sailing("X", "r", true, 10, 11) }, Status.NoConnection, null);
        }

        [Test]
        public void Empty()
        {
            Check(P, P, 0, new Sailing[0], Status.NoConnection, null);
        }

        [Test]
        public void MissingDeclaration()
        {
            Check(P, null, 10, new[] { first }, Status.Unknown, null);
        }

        [Test]
        public void EmptyDeclaration()
        {
            Check(P, Feature.None, 10, new[] { first }, Status.Incompatible, null);
        }

        [Test]
        public void Complete()
        {
            Check(P | Feature.Refrigeration, P | Feature.Refrigeration, 10, new[] { first }, Status.Found, "B");
        }

        [Test]
        public void Ordinal()
        {
            Check(P, P, 10, new[] { new Sailing("a", "R", true, 11, 20), first }, Status.Found, "B");
        }

        [Test]
        public void MissingSchedule()
        {
            Check(P, P, 0, null, Status.Unknown, null);
        }

        [Test]
        public void MissingArrival()
        {
            Check(P, P, null, new[] { first }, Status.Unknown, null);
        }

        [Test]
        public void NegativeArrival()
        {
            Check(P, P, -1, new[] { first }, Status.Invalid, null);
        }

        [Test]
        public void BadRange()
        {
            Check(P, P, 0, new[] { first, new Sailing("C", "R", true, 21, 20) }, Status.Invalid, null);
        }

        [Test]
        public void MissingClose()
        {
            Check(P, P, 0, new[] { first, new Sailing("C", "R", true, null, 20) }, Status.Unknown, null);
        }

        [Test]
        public void Epoch()
        {
            Check(P, P, 0, new[] { new Sailing("Z", "R", true, 0, 0) }, Status.Found, "Z");
        }

        [Test]
        public void MaxMinute()
        {
            Check(P, P, long.MaxValue, new[] { new Sailing("M", "R", true, long.MaxValue, long.MaxValue) }, Status.Found, "M");
        }
    }
}
