using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FerryDiversion;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B2213Tests
    {
        // WORKING_VALUE: simulation minutes from one epoch.
        [Test]
        public void ComparePorts()
        {
            var a = new Port("A", 10, 30, 10, 50);
            var b = new Port("B", 20, 5, 0, 50);
            var missing = new Port("C", 10, null, 0, 50);
            Check(F.Pallets, V.Compatible, 40, 60, State.Earliest, "A", 40, b, a);
            Check(F.Pallets, V.Compatible, 40, 60, State.Earliest, "A", 40, a, b);
            Check(F.Pallets, V.Compatible, 0, 60, State.Earliest, "B", 25, a, b);
            Check(F.Pallets, V.Compatible, 0, 60, State.Earliest, "A", 40,
                new Port("B", 20, 5, 0, 20), a);
            Check(F.Pallets, V.Compatible, 0, 25, State.NoOption, null, null, b);
            Check(F.Pallets, V.Compatible, 0, 60, State.Unknown, null, null, missing);
            Check(F.Pallets, V.Compatible, 0, 60, State.Partial, "B", 25, missing, b);
            Check(null, V.Unknown, 0, 60, State.Unknown, null, null, a);
            Check(F.None, V.Incompatible, 0, 60, State.Incompatible, null, null, a);
            Check(F.Pallets | F.Refrigeration, V.Compatible, 0, 60, State.Earliest,
                "Z", 0, new Port("Z", 0, 0, 0, 1));
            Check(F.Pallets, V.Compatible, null, 60, State.Unknown, null, null, a);
            Check(F.Pallets, V.Compatible, 60, 60, State.InvalidRange, null, null, a);
            Check(F.Pallets, V.Compatible, 0, 60, State.InvalidRange, null, null,
                new Port("X", 0, -1, 0, 1));
            Check(F.Pallets, V.Compatible, 0, 60, State.InvalidRange, null, null,
                new Port("X", 0, 1, 2, 1));
            Check(F.Pallets, V.Compatible, 0, 60, State.Overflow, null, null,
                new Port("X", 1, long.MaxValue, 0, 2));
        }

        static void Check(F? declared, V expectedFit, long? open, long? close,
            State expected, string id, long? start, params Port[] ports)
        {
            var fit = CargoFit.Check(F.Pallets, declared);
            var result = FerryDiversion.Choose(F.Pallets, declared, ports, open, close);
            Assert.That(fit.Status, Is.EqualTo(expectedFit));
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.PortId, Is.EqualTo(id));
            Assert.That(result.UnloadStart, Is.EqualTo(start));
        }
    }
}
