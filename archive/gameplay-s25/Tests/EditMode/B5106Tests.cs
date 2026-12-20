using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FencingStacks;

namespace Game.Tests.EditMode
{
    // B-5106: WORKING_VALUE, all masses in grams.
    public class B5106Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(7, Outcome.Overloaded, "bottom", 1)]
        [TestCase(8, Outcome.Safe, null, 0)]
        public void BottomSupportsOnlyLayersAbove(long limit, Outcome state, string id, long excess)
        {
            var layers = new[] { new Layer("top", 3, 0), new Layer("middle", 5, 3),
                new Layer("bottom", 2, limit) };
            var before = (Layer[])layers.Clone();
            var result = Check(layers, Pallets);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Stack.Value.State, Is.EqualTo(state));
            Assert.That(result.Stack.Value.LayerId, Is.EqualTo(id));
            Assert.That(result.Stack.Value.ExcessG, Is.EqualTo(excess));
            CollectionAssert.AreEqual(before, layers);
        }

        [Test]
        public void FirstOverloadWinsInInputOrder()
        {
            var layers = new[] { new Layer("Z", 5, 0), new Layer("z", 2, 3), new Layer("a", 1, 0) };
            var result = Check(layers, Pallets).Stack.Value;
            Assert.That(result.LayerId, Is.EqualTo("z"));
            Assert.That(result.ExcessG, Is.EqualTo(2));
        }

        [TestCase(null, 1, 0)]
        [TestCase(" ", 1, 0)]
        [TestCase("top", 1, 0)]
        [TestCase("base", 0, 0)]
        [TestCase("base", -1, 0)]
        [TestCase("base", 1, -1)]
        [TestCase("base", long.MaxValue, 0)]
        public void InvalidTailOverridesEarlierOverload(string id, long mass, long limit)
        {
            var layers = new[] { new Layer("top", 1, 0), new Layer("middle", 1, 0),
                new Layer(id, mass, limit) };
            var result = Check(layers, Pallets).Stack.Value;
            Assert.That(result.State, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.LayerId, Is.Null);
            Assert.That(result.ExcessG, Is.Zero);
        }

        [Test]
        public void MissingOrEmptyStackIsInvalid()
        {
            Assert.That(Check(null, Pallets).Stack.Value.State, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(new Layer[0], Pallets).Stack.Value.State, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void MaximumTotalIsValid()
        {
            var layers = new[] { new Layer("top", long.MaxValue - 1, 0),
                new Layer("base", 1, long.MaxValue - 1) };
            Assert.That(Check(layers, Pallets).Stack.Value.State, Is.EqualTo(Outcome.Safe));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void RefusalSkipsStack(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(null, declared);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Stack.HasValue, Is.False);
        }
    }
}
