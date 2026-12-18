using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CableReelCollectionWindow;

namespace Game.Tests.EditMode
{
    // All scenario inputs are WORKING_VALUE.
    public class B3611Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        private static void Check(Result result, Outcome status, long? start = null,
            string ids = "", CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(start, result.StartMinute);
            CollectionAssert.AreEqual(ids.Length == 0 ? Array.Empty<string>() : ids.Split(','), result.Ids);
        }

        [Test]
        public void EarliestAfterExpiryIncludesAllTiesAndPreservesInput()
        {
            var rows = new[] { new Window("a", 9, 20), new Window("X", 0, 5),
                new Window("Z", 9, 13), new Window("B", 3, 15) };
            var before = (Window[])rows.Clone();
            Check(Find(P, rows, 0, 4, 2), Outcome.Found, 9, "B,Z");
            CollectionAssert.AreEqual(before, rows);
        }

        [Test]
        public void ArrivalAndExactClose()
        {
            Check(Find(P, new[] { new Window("a", 1, 10), new Window("A", 5, 12) },
                7, 3, 2), Outcome.Found, 7, "A,a");
        }

        [Test]
        public void Touching()
        {
            Check(Find(P, new[] { new Window("A", 0, 5), new Window("B", 5, 10) },
                0, 1, 2), Outcome.NoSolution);
        }

        [Test]
        public void NoSubstitutionDuringService()
        {
            Check(Find(P, new[] { new Window("A", 0, 10), new Window("B", 0, 5),
                new Window("C", 5, 10) }, 0, 6, 2), Outcome.NoSolution);
        }

        [Test]
        public void InsufficientSupply()
        {
            Check(Find(P, Array.Empty<Window>(), 0, 1, 1), Outcome.NoSolution);
            Check(Find(P, new[] { new Window("A", 0, 10) }, 0, 1, 2), Outcome.NoSolution);
        }

        [Test]
        public void CargoFitFirst()
        {
            Check(Find(null, null, -1, 0, 0), Outcome.NotEvaluated, fit: CargoFit.Verdict.Unknown);
            Check(Find(CargoFit.Feature.None, null, -1, 0, 0), Outcome.NotEvaluated,
                fit: CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidWindowsEvenAfterValidMatch()
        {
            var valid = new Window("A", 0, 3);
            foreach (var bad in new[] { default(Window), new Window("", 0, 1),
                new Window(" ", 0, 1), new Window("A", 4, 6), new Window("B", -1, 1),
                new Window("B", 3, 3), new Window("B", 4, 3) })
                Check(Find(P, new[] { valid, bad }, 0, 1, 1), Outcome.InvalidData);
        }

        [Test]
        public void InvalidRequest()
        {
            var rows = Array.Empty<Window>();
            Check(Find(P, null, 0, 1, 1), Outcome.InvalidData);
            Check(Find(P, rows, -1, 1, 1), Outcome.InvalidData);
            Check(Find(P, rows, 0, 0, 1), Outcome.InvalidData);
            Check(Find(P, rows, 0, 1, 0), Outcome.InvalidData);
        }

        [Test]
        public void MinuteLimit()
        {
            const long max = long.MaxValue;
            var rows = new[] { new Window("A", max - 2, max) };
            Check(Find(P, rows, max - 2, 2, 1), Outcome.Found, max - 2, "A");
            Check(Find(P, rows, max - 1, 2, 1), Outcome.InvalidData);
            Check(Find(P, rows, 0, 3, 1), Outcome.NoSolution);
        }
    }
}
