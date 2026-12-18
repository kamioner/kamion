using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageTourStack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture masses, capacities and dimensions.
    public class B3205Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Assert.AreEqual((Status.Unknown, 0L, 0), Summary(null, null));
            Assert.AreEqual((Status.Incompatible, 0L, 0), Summary(CargoFit.Feature.None, null));
            Assert.AreEqual((Status.Unknown, 0L, 0), Summary((CargoFit.Feature)8, null));
        }

        static (Status, long, int) Summary(CargoFit.Feature? declared, Crate[] crates)
        {
            var result = Check(declared, crates);
            return (result.Status, result.TotalKg, result.Violations.Count);
        }

        [Test]
        public void ExactLimitsAndOrdinalIds()
        {
            var crates = new[] {
                new Crate("z", 20, 11, 800, 600),
                new Crate("A", 5, 6, 800, 600),
                new Crate("a", 6, 0, 700, 500)
            };
            var original = (Crate[])crates.Clone();
            Assert.AreEqual((Status.Feasible, 31L, 0), Summary(Pallets, crates));
            CollectionAssert.AreEqual(original, crates);
        }

        [Test]
        public void CombinedMassOverloadsBottomOnly()
        {
            var result = Check(Pallets, new[] {
                new Crate("Z", 20, 10, 800, 600),
                new Crate("A", 5, 6, 800, 600),
                new Crate("B", 6, 0, 700, 500)
            });
            Assert.AreEqual(Status.Infeasible, result.Status);
            Assert.AreEqual(31L, result.TotalKg);
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(Issue.Overload, result.Violations[0].Kind);
            Assert.AreEqual("Z", result.Violations[0].SupportId);
        }

        [Test]
        public void ReportsBothAxesWithoutRotationInStackOrder()
        {
            var result = Check(Pallets, new[] {
                new Crate("Z", 20, 10, 800, 600),
                new Crate("A", 5, 6, 600, 800),
                new Crate("B", 6, 0, 700, 500)
            });
            var issues = result.Violations;
            Assert.AreEqual(Status.Infeasible, result.Status);
            Assert.AreEqual(3, issues.Count);
            Assert.AreEqual((Issue.Overload, "Z"), (issues[0].Kind, issues[0].SupportId));
            Assert.AreEqual((Issue.Overhang, "Z", "A"),
                (issues[1].Kind, issues[1].SupportId, issues[1].OverhangingId));
            Assert.AreEqual((Issue.Overhang, "A", "B"),
                (issues[2].Kind, issues[2].SupportId, issues[2].OverhangingId));
        }

        [Test]
        public void RejectsInvalidDataWithoutPartialResults()
        {
            var valid = new Crate("A", 1, 0, 1, 1);
            var invalid = (Status.InvalidData, 0L, 0);
            Assert.AreEqual(invalid, Summary(Pallets, null));
            Assert.AreEqual(invalid, Summary(Pallets, Array.Empty<Crate>()));
            foreach (var bad in new[] {
                valid, new Crate(" ", 1, 0, 1, 1), new Crate("", 1, 0, 1, 1),
                new Crate("B", -1, 0, 1, 1), new Crate("B", 1, -1, 1, 1),
                new Crate("B", 1, 0, 0, 1), new Crate("B", 1, 0, 1, -1),
                new Crate("B", long.MaxValue, 0, 1, 1)
            })
                Assert.AreEqual(invalid, Summary(Pallets, new[] { valid, bad }));
        }
    }
}
