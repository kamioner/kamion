using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.NurseryIsolation.Outcome;

namespace Game.Tests.EditMode
{
    public class B2807Tests
    {
        [Test]
        public void FindsOnlyForbiddenNeighboursAfterCargoCheck()
        {
            // WORKING_VALUE
            var rules = new[] { ("A", "B") };
            Check(null, null, null, Outcome.Unknown);
            Check(Feature.None, null, null, Outcome.Incompatible);
            Check(Feature.Pallets, new[] { "B", "A" }, rules, Outcome.Found, (0, 1));
            Check(Feature.Pallets, new[] { "B", null, "A" }, rules, Outcome.NoMatch);
            Check(Feature.Pallets, new[] { "A", "B", "A", null, "B", "A" },
                new[] { ("A", "B"), ("B", "A") }, Outcome.Found, (0, 1), (1, 2), (4, 5));
            Check(Feature.Pallets, new[] { "A", "B", " " }, rules, Outcome.InvalidInput);
            Check(Feature.Pallets, new[] { "A" }, new[] { ("A", "") }, Outcome.InvalidInput);
            Check(Feature.Pallets, null, rules, Outcome.InvalidInput);
            Check(Feature.Pallets, new[] { "A" }, null, Outcome.InvalidInput);
            Check(Feature.Pallets, new[] { "a", "B" }, rules, Outcome.NoMatch);
        }

        private static void Check(Feature? declared, string[] slots, (string, string)[] rules,
            Outcome expected, params (int, int)[] pairs)
        {
            var result = NurseryIsolation.Find(declared, slots, rules);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Conflicts, Is.EqualTo(pairs));
        }
    }
}
