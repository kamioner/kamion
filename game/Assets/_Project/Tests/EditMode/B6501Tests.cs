using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CinemaScreen;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions and film ratios.
    public class B6501Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void LargestFitsAtBothLimitsWithEquivalentRatio()
        {
            var result = CinemaScreen.Select(Pallets | Feature.Refrigeration, 3200, 1800, 32, 18,
                new[] { new Screen("a", 1600, 900), new Screen("b", 3200, 1800),
                        new Screen("c", 3184, 1791) });
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("b", result.Selected.Value.Id);
            Assert.AreEqual(5760000L, result.Selected.Value.AreaMm2);
        }

        [Test]
        public void EqualWidthDoesNotExcuseWrongRatio()
        {
            var result = CinemaScreen.Select(Pallets, 3200, 2000, 16, 9,
                new[] { new Screen("bad", 3200, 1801), new Screen("ok", 3200, 1800) });
            Assert.AreEqual("ok", result.Selected.Value.Id);
        }

        [Test]
        public void NoFitForEitherExceededLimitWrongRatioOrEmptyCatalog()
        {
            var screens = new[] { new Screen("x", 3200, 1800) };
            CheckNoFit(3199, 1800, screens);
            CheckNoFit(3200, 1799, screens);
            CheckNoFit(3200, 1800, new Screen[0]);
            CheckNoFit(3200, 1800, new[] { new Screen("x", 3200, 1799) });
        }

        private static void CheckNoFit(int width, int height, Screen[] screens)
        {
            var result = CinemaScreen.Select(Pallets, width, height, 16, 9, screens);
            Assert.AreEqual(Outcome.NoFit, result.Status);
            Assert.IsNull(result.Selected);
        }

        [Test]
        public void InvalidDefinitionsInvalidateEvenAnEarlierWinner()
        {
            var good = new Screen("x", 1, 1);
            foreach (var bad in new[] { default(Screen), new Screen(null, 1, 1),
                new Screen(" ", 1, 1), new Screen(" x", 1, 1), good,
                new Screen("x", 2, 2), new Screen("y", 0, 1), new Screen("y", 1, -1) })
                CheckInvalid(1, 1, 1, 1, new[] { good, bad });
        }

        [Test]
        public void MissingCatalogOrNonPositiveParametersAreInvalid()
        {
            var empty = new Screen[0];
            CheckInvalid(1, 1, 1, 1, null);
            CheckInvalid(0, 1, 1, 1, empty);
            CheckInvalid(1, -1, 1, 1, empty);
            CheckInvalid(1, 1, 0, 1, empty);
            CheckInvalid(1, 1, 1, -1, empty);
        }

        private static void CheckInvalid(int width, int height, int x, int y, Screen[] screens)
        {
            var result = CinemaScreen.Select(Pallets, width, height, x, y, screens);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Selected);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)8, Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void CheckBlocked(Feature? declared, Verdict expected)
        {
            var result = CinemaScreen.Select(declared, 0, 0, 0, 0, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Selected);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutSortingInput()
        {
            var lower = new Screen("a", 2, 1);
            var upper = new Screen("Z", 2, 1);
            var screens = new[] { lower, upper };
            foreach (var input in new[] { screens, screens, new[] { upper, lower } })
                Assert.AreEqual("Z", CinemaScreen.Select(Pallets, 2, 1, 2, 1, input).Selected.Value.Id);
            Assert.AreEqual(lower, screens[0]);
            Assert.AreEqual(upper, screens[1]);
        }

        [Test]
        public void ExactProductsAcrossInt32Range()
        {
            const int max = int.MaxValue;
            var result = CinemaScreen.Select(Pallets, max, max, max, max,
                new[] { new Screen("a", max - 1, max - 1), new Screen("b", max, max) });
            Assert.AreEqual((long)max * max, result.Selected.Value.AreaMm2);
            var mismatch = CinemaScreen.Select(Pallets, max, max, 65536, 65536,
                new[] { new Screen("wrap", 131072, 65536) });
            Assert.AreEqual(Outcome.NoFit, mismatch.Status);
        }
    }
}
