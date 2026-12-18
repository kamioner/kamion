using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Bin = Game.Gameplay.QuarryBin.Bin;
using Outcome = Game.Gameplay.QuarryBin.Outcome;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample fractions, IDs, masses and simulation minutes.
    public class B2510Tests
    {
        private const Feature bulk = Feature.LooseBulk;
        private static Bin P(string id, long capacity, long stored = 0, string fraction = "X",
            long from = 10, long until = 20) => new Bin(id, fraction, stored, capacity, from, until);

        private static readonly Bin[] best =
        {
            P("A", 1500), P("B", 1250, 200), P("C", 1100, 100, "Y")
        };

        private static void Check(Feature? declared, long load, Bin[] bins,
            Outcome expected, string id = null, long? free = null)
        {
            var result = QuarryBin.Choose(declared, "X", load, 10, bins);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.BinId, Is.EqualTo(id));
            Assert.That(result.FreeKg, Is.EqualTo(free));
        }

        [Test] public void Missing() =>
            Check(null, 1000, best, Outcome.Unknown);

        [Test] public void None() =>
            Check(Feature.None, 1000, best, Outcome.Incompatible);

        [Test] public void Best() =>
            Check(bulk, 1000, best, Outcome.Success, "B", 50);

        [Test] public void Split() =>
            Check(bulk, 1000, new[] { P("A", 600), P("B", 400) }, Outcome.NoSolution);

        [Test] public void Empty() =>
            Check(bulk, 1000, new[] { P("A", 1000, 0, "Y") }, Outcome.Success, "A", 0);

        [Test] public void Ordinal() =>
            Check(bulk, 1000, new[] { P("a", 1000), P("Z", 1000) }, Outcome.Success, "Z", 0);

        [Test] public void Closed() =>
            Check(bulk, 1000, new[] { P("A", 1000, from: 9, until: 10) }, Outcome.NoSolution);

        [Test] public void Future() =>
            Check(bulk, 1000, new[] { P("A", 1000, from: 11) }, Outcome.NoSolution);

        [Test] public void Overflow() =>
            Check(bulk, 1000, new[] { P("A", long.MaxValue, long.MaxValue - 1) }, Outcome.NoSolution);

        [Test] public void Duplicate() =>
            Check(bulk, 1000, new[] { P("A", 1000), P("A", 2000) }, Outcome.InvalidInput);

        [Test] public void InvalidMass() =>
            Check(bulk, 1000, new[] { P("A", 1000), P("B", 1, 2) }, Outcome.InvalidInput);

        [Test] public void InvalidWindow() =>
            Check(bulk, 1000, new[] { P("A", 1000, until: 10, from: 10) }, Outcome.InvalidInput);

        [Test] public void ZeroLoad() =>
            Check(bulk, 0, best, Outcome.InvalidInput);

        [Test] public void NoBins() =>
            Check(bulk, 1000, new Bin[0], Outcome.NoSolution);
    }
}
