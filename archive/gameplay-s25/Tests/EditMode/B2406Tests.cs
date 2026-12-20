using Game.Gameplay;
using Cnf = Game.Gameplay.RailDrop.Confirmation;
using O = Game.Gameplay.RailDrop.Outcome;
using F = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2406Tests
    {
        // WORKING_VALUE: fictional trailer X and terminal confirmations.
        private const F P = F.Pallets;
        private static Cnf C(long minute, string stand = "B", string trailer = "X")
            => new Cnf(trailer, stand, minute);
        private static Cnf[] A(params Cnf[] items) => items;

        private static void Check(string name, F? declared, long from, long until,
            Cnf[] accepted, Cnf[] detached, O expected, long? minute = null, string stand = null)
        {
            var result = RailDrop.Evaluate("X", declared, from, until, accepted, detached);
            var release = result.Release;
            Assert.AreEqual(expected, result.Status, name);
            Assert.AreEqual(minute, release?.Minute, name);
            Assert.AreEqual(stand, release?.StandId, name);
            Assert.AreEqual(minute.HasValue ? "X" : null, release?.TrailerId, name);
        }

        [Test]
        public void TractorNeedsConfirmedHandoff()
        {
            Check("success", P, 10, 20, A(C(10)), A(C(13)), O.Released, 13, "B");
            Check("early", P, 10, 20, A(C(12)), A(C(11)), O.NoSolution);
            Check("equal", P, 10, 20, A(C(12)), A(C(12)), O.NoSolution);
            Check("stand", P, 10, 20, A(C(12)), A(C(13, "b")), O.NoSolution);
            Check("wrong acceptance", P, 10, 20, A(C(12, "B", "Y")), A(C(13)), O.NoSolution);
            Check("wrong detach", P, 10, 20, A(C(12)), A(C(13, "B", "Y")), O.NoSolution);
            Check("outside", P, 10, 20, A(C(9)), A(C(13)), O.NoSolution);
            Check("end", P, 10, 20, A(C(12)), A(C(20)), O.NoSolution);
            Check("missing", null, 10, 20, A(C(12)), A(C(13)), O.Unknown);
            Check("empty", F.None, 10, 20, A(C(12)), A(C(13)), O.Incompatible);
            Check("window", P, 10, 10, A(), A(), O.InvalidInput);
            Check("bad id", P, 10, 20, A(C(12)), A(C(13), C(14, " ")), O.InvalidInput);
            Check("negative", P, 10, 20, A(C(-1)), A(), O.InvalidInput);
            Check("absent list", P, 10, 20, null, A(), O.InvalidInput);
            Check("tie", P, 10, 20, A(C(15), C(10, "a"), C(11)),
                A(C(17), C(13, "a"), C(13)), O.Released, 13, "B");
            const long max = long.MaxValue;
            Check("limit", P, max - 2, max, A(C(max - 2)), A(C(max - 1)), O.Released, max - 1, "B");
        }
    }
}
