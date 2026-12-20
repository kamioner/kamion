using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassBandstandRelease;

namespace Game.Tests.EditMode
{
    // Fictional scenario, WORKING_VALUE.
    public class B10910Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Stand Stage(string id) => new Stand
        {
            Id = id, Required = new[] { new Item("scores", 3), new Item("drums", 2) }
        };

        private static Receipt Drop(string id, long minute, params Item[] items) =>
            new Receipt { Id = id, StandId = "A", Minute = minute, Items = items };

        [Test]
        public void PartialReceiptsKeepFirstMinuteAndSeparateShortages()
        {
            var partial = Drop("b", 1440, new Item("scores", 1));
            partial.StandId = "a";
            var result = Evaluate(Pallets, new[] { Stage("a"), Stage("A") }, new[]
            {
                Drop("z", 1439, new Item("scores", 2), new Item("drums", 2)),
                partial,
                Drop("a", 1441, new Item("scores", 1)),
                Drop("c", 1442, new Item("drums", 1))
            });
            Assert.IsTrue(result.Verdict == CargoFit.Verdict.Compatible);
            Assert.IsTrue(result.Releases.Count == 2);
            var ready = result.Releases[0];
            Assert.IsTrue(ready.StandId == "A" && ready.FirstMinute == 1441);
            Assert.IsTrue(ready.Missing.Count == 0);
            var waiting = result.Releases[1];
            Assert.IsTrue(waiting.StandId == "a" && waiting.FirstMinute == null);
            Assert.IsTrue(waiting.Missing.Count == 2);
            Assert.IsTrue(waiting.Missing[0].Category == "drums" && waiting.Missing[0].Units == 2);
            Assert.IsTrue(waiting.Missing[1].Category == "scores" && waiting.Missing[1].Units == 2);
        }

        [Test]
        public void LastReceiptCompletesBothCategories()
        {
            var log = new[]
            {
                Drop("z", 0, new Item("scores", 2), new Item("drums", 1)),
                Drop("a", 7, new Item("scores", 1), new Item("drums", 1))
            };
            var stages = new[] { Stage("A") };
            var before = Evaluate(Pallets, stages, new[] { log[0] }).Releases[0];
            Assert.IsTrue(before.FirstMinute == null && before.Missing.Count == 2);
            Assert.IsTrue(before.Missing[0].Units == 1 && before.Missing[1].Units == 1);
            var after = Evaluate(Pallets, stages, log).Releases[0];
            Assert.IsTrue(after.FirstMinute == 7 && after.Missing.Count == 0);
            var again = Evaluate(Pallets, stages, log).Releases[0];
            Assert.IsTrue(again.FirstMinute == 7 && again.Missing.Count == 0);
            Assert.IsTrue(log[0].Id == "z" && log[0].Items[0].Units == 2);
            Assert.IsTrue(stages[0].Required[0].Units == 3 && before.Missing.Count == 2);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.IsTrue(unknown.Verdict == CargoFit.Verdict.Unknown && unknown.Releases == null);
            var denied = Evaluate(CargoFit.Feature.None, null, null);
            Assert.IsTrue(denied.Verdict == CargoFit.Verdict.Incompatible && denied.Releases == null);
        }

        [Test]
        public void RejectsBadReferencesQuantitiesAndOrder()
        {
            var stages = new[] { Stage("A") };
            var item = new Item("scores", 1);
            var other = Drop("x", 0, item);
            other.StandId = "B";
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { other }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { Drop(" ", 0, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { Drop("x", -1, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { Drop("x", 0, new Item("bad", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { Drop("x", 0, new Item("scores", 0)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { Drop("x", 1, item), Drop("y", 0, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, stages, new[] { Drop("x", 0, item), Drop("x", 0, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Stage("A"), Stage("A") }, Array.Empty<Receipt>()));
        }

        [Test]
        public void ChecksOverflowEvenAfterOpening()
        {
            var full = Drop("z", 0, new Item("scores", long.MaxValue), new Item("drums", 2));
            var stages = new[] { Stage("A") };
            Assert.IsTrue(Evaluate(Pallets, stages, new[] { full }).Releases[0].FirstMinute == 0);
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, stages,
                new[] { full, Drop("a", 0, new Item("scores", 1)) }));
        }
    }
}
