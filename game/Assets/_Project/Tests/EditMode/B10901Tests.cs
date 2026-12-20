using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BrassCaseMassMatch;

namespace Game.Tests.EditMode
{
    public class B10901Tests
    {
        // WORKING_VALUE
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Section Need(string id = "A", int count = 1) => new Section
        {
            Id = id, InstrumentType = "horn", MinGrams = 100, MaxGrams = 200, Required = count
        };

        static Case Item(string id, int grams = 150, string section = "A",
            string type = "horn", bool damaged = false) => new Case
        {
            Id = id, Grams = grams, SectionId = section, InstrumentType = type, Damaged = damaged
        };

        [Test]
        public void PartitionsCasesAndPreservesInput()
        {
            var rules = new[] { Need("B"), Need() };
            var items = new[] { Item("a"), Item("z", 201), Item("Z"), Item("x", 99),
                Item("b", section: "B"), Item("d", 300, type: "other", damaged: true),
                Item("w", type: "Horn") };
            var first = Match(Pallets, rules, items);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Covered, first.Status);
            Assert.AreEqual(2, first.Sections.Count);
            var a = first.Sections[0];
            Assert.AreEqual("A", a.SectionId);
            Assert.AreEqual(new[] { "Z" }, a.Selected);
            Assert.AreEqual(new[] { "a" }, a.Surplus);
            Assert.AreEqual(new[] { "x", "z" }, a.OutsideRange);
            Assert.AreEqual(new[] { "d" }, a.Damaged);
            Assert.AreEqual(new[] { "w" }, a.WrongType);
            Assert.AreEqual(new[] { "b" }, first.Sections[1].Selected);
            Assert.AreEqual("B", rules[0].Id);
            Assert.AreEqual("a", items[0].Id);
            var again = Match(Pallets, rules, items);
            Assert.AreEqual(a.Selected, again.Sections[0].Selected);
            Assert.AreEqual(a.OutsideRange, again.Sections[0].OutsideRange);
        }

        [TestCase(100)]
        [TestCase(200)]
        public void IncludesBoundary(int grams)
        {
            var match = Match(Pallets, new[] { Need() }, new[] { Item("i", grams) });
            Assert.AreEqual(Outcome.Covered, match.Status);
            Assert.AreEqual(new[] { "i" }, match.Sections[0].Selected);
            Assert.AreEqual(0, match.Sections[0].Missing);
        }

        [Test]
        public void ShortageDoesNotOverflow()
        {
            var result = Match(Pallets, new[] { Need("A", int.MaxValue), Need("B") },
                new[] { Item("i") });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(int.MaxValue - 1, result.Sections[0].Missing);
            Assert.AreEqual(1, result.Sections[1].Missing);
        }

        [Test]
        public void InvalidInputReturnsNoAllocation()
        {
            var rules = new[] { Need() };
            var items = new[] { Item("i") };
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, null, items).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { Need(), Need() }, items).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, rules, new[] { Item(" ") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, rules, new[] { Item("i", -1) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, rules, new[] { Item("i", section: "B") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, rules, new[] { Item("i"), Item("i") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { Need(count: -1) }, items).Status);
            rules[0].MaxGrams = 99;
            var invalid = Match(Pallets, rules, items);
            Assert.AreEqual(Outcome.InvalidData, invalid.Status);
            Assert.IsNull(invalid.Sections);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FitPrecedesValidation(bool known)
        {
            var result = Match(known ? CargoFit.Feature.None : (CargoFit.Feature?)null, null, null);
            Assert.AreEqual(known ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Sections);
        }
    }
}
