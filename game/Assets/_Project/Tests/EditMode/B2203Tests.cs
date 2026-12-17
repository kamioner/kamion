using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FerryLane;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario inputs in these tests.
    public class B2203Tests
    {
        const Feature Pallets = Feature.Pallets;

        static Section Open(string id, long? mm) => new Section(id, false, mm, 10, 20);

        static void Expect(Result result, Outcome status, string id = null, long? remaining = null,
            Verdict fit = Verdict.Compatible)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.Id);
            Assert.AreEqual(remaining, result.RemainingMm);
        }

        [Test]
        public void BestFitAndHalfOpenWindow()
        {
            var lanes = new[] { Open("L", 18000), new Section("A", true, 16500, 10, 20),
                Open("S", 16499), Open("B", 16500) };
            Expect(Select(Pallets, Pallets, 10, 16000, 500, lanes), Outcome.Selected, "B", 0);
            Expect(Select(Pallets, Pallets, 19, 16000, 501, lanes), Outcome.Selected, "L", 1499);
            Expect(Select(Pallets, Pallets, 20, 16000, 500, lanes), Outcome.NoSpace);
            Expect(Select(Pallets, Pallets, 9, 16000, 500, lanes), Outcome.NoSpace);
            Expect(Select(Pallets, Pallets, 10, 16000, 500,
                new[] { lanes[1], lanes[2], Open("Z", 0) }), Outcome.NoSpace);
        }

        [Test]
        public void OrdinalTieInBothOrders()
        {
            var a = Open("a", 17000);
            var z = Open("Z", 17000);
            foreach (var lanes in new[] { new[] { a, z }, new[] { z, a } })
                Expect(Select(Pallets, Pallets, 10, 16000, 500, lanes), Outcome.Selected, "Z", 500);
        }

        [Test]
        public void DeclarationPrecedesSelection()
        {
            var lanes = new[] { Open("P", 16000) };
            Expect(Select(Pallets, null, 10, 16000, 0, lanes), Outcome.Unknown, fit: Verdict.Unknown);
            Expect(Select(Pallets, Feature.None, 10, 16000, 0, lanes),
                Outcome.Incompatible, fit: Verdict.Incompatible);
            const Feature both = Pallets | Feature.Refrigeration;
            Expect(Select(both, both, 10, 16000, 0, lanes), Outcome.Selected, "P", 0);
            Expect(Select(both, Pallets, 10, long.MaxValue, 1, null),
                Outcome.Incompatible, fit: Verdict.Incompatible);
        }

        [Test]
        public void MissingZeroRangesAndOverflow()
        {
            var lanes = new[] { Open("P", long.MaxValue) };
            Expect(Select(Pallets, Pallets, 10, 16000, null, lanes), Outcome.Unknown);
            Expect(Select(Pallets, Pallets, 10, 16000, 0, null), Outcome.Unknown);
            Expect(Select(Pallets, Pallets, 10, 16000, 0, new Section[0]), Outcome.NoSpace);
            Expect(Select(Pallets, Pallets, 10, 16000, 0, new[] { Open("P", null) }), Outcome.Unknown);
            Expect(Select(Pallets, Pallets, 10, 0, 0, lanes), Outcome.InvalidRange);
            Expect(Select(Pallets, Pallets, 10, 16000, -1, lanes), Outcome.InvalidRange);
            Expect(Select(Pallets, Pallets, 10, 16000, 0,
                new[] { new Section("P", false, 16000, 10, 10) }), Outcome.InvalidRange);
            Expect(Select(Pallets, Pallets, 10, long.MaxValue, 1, lanes), Outcome.Overflow);
            Expect(Select(Pallets, Pallets, 10, long.MaxValue, 0, lanes), Outcome.Selected, "P", 0);
        }
    }
}
