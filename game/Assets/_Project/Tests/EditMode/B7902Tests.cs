using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueMirror;

namespace Game.Tests.EditMode
{
    public sealed class B7902Tests
    {
        // WORKING_VALUE: sample pane labels and inventory dimensions.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MirrorsEachRowWithoutSwappingRows()
        {
            var inside = new[] { new[] { "A", "B", "C" }, new[] { "D", "E", "F" } };
            var outside = new[] { new[] { "C", "B", "A" }, new[] { "F", "E", "D" } };
            var result = Check(Pallets | CargoFit.Feature.LooseBulk, inside, outside);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Match, result.Result);
            Assert.AreEqual(null, result.FirstDifference);
            Assert.AreEqual("ABCDEF", string.Concat(inside[0]) + string.Concat(inside[1]));
            Assert.AreEqual("CBAFED", string.Concat(outside[0]) + string.Concat(outside[1]));
        }

        [Test]
        public void SingleColumnKeepsOrderAndCase()
        {
            var grid = new[] { new[] { "a" }, new[] { "A" } };
            Assert.AreEqual(Outcome.Match, Check(Pallets, grid, grid).Result);
            var result = Check(Pallets, grid, new[] { new[] { "a" }, new[] { "b" } });
            Assert.AreEqual(1, result.FirstDifference.Value.Row);
            Assert.AreEqual(0, result.FirstDifference.Value.Column);
        }

        [Test]
        public void ReportsFirstOutsideDifferenceRepeatably()
        {
            var inside = new[] { new[] { "A", "B", "C" }, new[] { "D", "E", "F" } };
            var outside = new[] { new[] { "C", "b", "Z" }, new[] { "X", "E", "D" } };
            var result = Check(Pallets, inside, outside);
            Assert.AreEqual(Outcome.Mismatch, result.Result);
            var first = result.FirstDifference.Value;
            Assert.AreEqual(0, first.Row);
            Assert.AreEqual(1, first.Column);
            Assert.AreEqual("B", first.ExpectedId);
            Assert.AreEqual("b", first.ActualId);
            Assert.AreEqual(result, Check(Pallets, inside, outside));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(null, result.Result);
            Assert.AreEqual(null, result.FirstDifference);
        }

        [Test]
        public void RejectsMalformedGridsOnEitherSideBeforeReportingDifferences()
        {
            var valid = new[] { new[] { "A" }, new[] { "B" } };
            foreach (var bad in new string[][][]
            {
                null, new string[0][], new[] { new string[0], new string[0] },
                new[] { new[] { "X" } }, new[] { new[] { "X" }, null },
                new[] { new[] { "X" }, new[] { "Y", "Z" } },
                new[] { new[] { "X", "Y" }, new[] { "Z", "W" } },
                new[] { new[] { "X" }, new string[] { null } },
                new[] { new[] { "X" }, new[] { " " } },
                new[] { new[] { "X" }, new[] { "X" } }
            })
            {
                Invalid(valid, bad);
                Invalid(bad, valid);
            }
        }

        [Test]
        public void RejectsCellCountBeyondIntRange()
        {
            var grid = new string[65536][];
            grid[0] = new string[32768];
            Invalid(grid, grid);
        }

        private static void Invalid(string[][] inside, string[][] outside)
        {
            var result = Check(Pallets, inside, outside);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Result);
            Assert.AreEqual(null, result.FirstDifference);
        }
    }
}
