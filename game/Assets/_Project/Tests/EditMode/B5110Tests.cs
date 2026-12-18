using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FencingCrew;

namespace Game.Tests.EditMode
{
    // Dane scenariuszy: WORKING_VALUE.
    public class B5110Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Shift[] Operators => new[] { new Shift("o1", 5, 10), new Shift("o2", 10, 15) };
        private static Shift[] Crew => new[] { new Shift("c", 9, 13) };

        [Test]
        public void ExactFitAcrossOperatorChange()
        {
            Assert.That(Find(Pallets, 8, 4, Operators, Crew), Is.EqualTo((Status.Found, (long?)9, (long?)1)));
        }

        [Test]
        public void FiveMinutesDoNotFit()
        {
            AssertEmpty(Status.NoWindow, Find(Pallets, 8, 5, Operators, Crew));
        }

        [Test]
        public void EarliestContinuousCrewWindowPreservesInput()
        {
            var shifts = new[] { new Shift("C", 11, 12), new Shift("a", 5, 7),
                new Shift("c", 9, 11), new Shift("d", 8, 10), new Shift("e", 13, 20) };
            var copy = (Shift[])shifts.Clone();
            var result = Find(Pallets, 5, 4, new[] { new Shift("o", 0, 20) }, shifts);
            Assert.That(result, Is.EqualTo((Status.Found, (long?)8, (long?)3)));
            Assert.That(shifts, Is.EqualTo(copy));
        }

        [Test]
        public void ArrivalInsideWindowCanStartImmediately()
        {
            Assert.That(Find(Pallets, 10, 3, Operators, Crew), Is.EqualTo((Status.Found, (long?)10, (long?)0)));
        }

        [Test]
        public void OppositeSidesTouchingHaveNoOverlap()
        {
            AssertEmpty(Status.NoWindow, Find(Pallets, 0, 1, Operators, new[] { new Shift("c", 15, 20) }));
        }

        [Test]
        public void EmptyRosterHasNoWindow()
        {
            AssertEmpty(Status.NoWindow, Find(Pallets, 0, 1, Operators, System.Array.Empty<Shift>()));
        }

        [TestCase(-1L, 1L)]
        [TestCase(0L, 0L)]
        [TestCase(0L, -1L)]
        [TestCase(long.MaxValue, 1L)]
        public void InvalidTimes(long arrival, long duration)
        {
            AssertEmpty(Status.InvalidData, Find(Pallets, arrival, duration, Operators, Crew));
        }

        [TestCase("o1", 1, 2)]
        [TestCase("c", 1, 2)]
        [TestCase(" ", 1, 2)]
        [TestCase("x", -1, 2)]
        [TestCase("x", 2, 2)]
        [TestCase("x", 3, 2)]
        public void InvalidShiftEvenAfterValidMatch(string id, int from, int to)
        {
            AssertEmpty(Status.InvalidData, Find(Pallets, 8, 4, Operators, new[] { Crew[0], new Shift(id, from, to) }));
        }

        [Test]
        public void MissingRosterIsInvalid()
        {
            AssertEmpty(Status.InvalidData, Find(Pallets, 8, 4, null, Crew));
        }

        [Test]
        public void MissingDeclaration()
        {
            AssertEmpty(Status.Unknown, Find(null, 8, 4, Operators, Crew));
        }

        [Test]
        public void MissingPallets()
        {
            AssertEmpty(Status.Incompatible, Find(CargoFit.Feature.None, 8, 4, Operators, Crew));
        }

        [Test]
        public void LateWindowDoesNotWrap()
        {
            const long end = long.MaxValue;
            var a = new[] { new Shift("o", end - 1, end) };
            var b = new[] { new Shift("c", end - 1, end) };
            AssertEmpty(Status.NoWindow, Find(Pallets, 0, 2, a, b));
            Assert.That(Find(Pallets, 0, 1, a, b), Is.EqualTo((Status.Found, (long?)(end - 1), (long?)(end - 1))));
        }

        private static void AssertEmpty(Status expected, (Status Status, long? Start, long? Wait) result)
        {
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Start, Is.Null);
            Assert.That(result.Wait, Is.Null);
        }
    }
}
