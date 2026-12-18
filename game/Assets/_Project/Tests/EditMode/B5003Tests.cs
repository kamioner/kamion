using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkClamps;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic board types, parts and quantities.
    public class B5003Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Board[] Types() => new[]
        {
            new Board { Id = "A", StartCap = "L", EndCap = "R" },
            new Board { Id = "B", StartCap = "C", EndCap = "C" }
        };

        private static Run Path(bool loop, params string[] ids) =>
            new Run { Id = "1", Loop = loop, Boards = ids };

        private static Joint Link(string from, string to, string part, long units) =>
            new Joint { From = from, To = to, Part = part, Units = units };

        private static Stock Have(string part, long units) => new Stock { Part = part, Units = units };

        [Test]
        public void OpenAndLoopShareStockOnce()
        {
            var open = Path(false, "A", "B");
            var loop = Path(true, "A", "B");
            loop.Id = "2";
            var runs = new[] { open, loop };
            var links = new[] { Link("A","B","x",2), Link("B","A","Z",3) };
            var stock = new[] { Have("x",3), Have("L",1), Have("Z",5) };
            var result = Check(Pallets, runs, Types(), links, stock);
            Assert.AreEqual(Status.Shortage, result.Status);
            Assert.AreEqual(4, result.Plan.Count);
            Verify(result.Plan[0], "C", 1, 0, 1);
            Verify(result.Plan[1], "L", 1, 1, 0);
            Verify(result.Plan[2], "Z", 3, 5, 0);
            Verify(result.Plan[3], "x", 4, 3, 1);
            var repeat = Check(Pallets, runs, Types(), links, stock);
            Assert.AreEqual(result.Status, repeat.Status);
            CollectionAssert.AreEqual(result.Plan, repeat.Plan);
            Assert.AreEqual(3L, stock[0].Units);
            CollectionAssert.AreEqual(new[] { "A", "B" }, open.Boards);
        }

        private static void Verify(Line line, string part, long required, long available, long missing)
        {
            Assert.AreEqual(part, line.Part);
            Assert.AreEqual(required, line.Required);
            Assert.AreEqual(available, line.Available);
            Assert.AreEqual(missing, line.Missing);
        }

        [Test]
        public void ReverseNeedsItsOwnRule()
        {
            var runs = new[] { Path(false, "B", "A") };
            var result = Check(Pallets, runs, Types(), new[] { Link("A","B","x",1) }, new Stock[0]);
            Assert.AreEqual(Status.NoJoint, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void SingleOpenHasTwoCapsEvenWhenIdentical()
        {
            var result = Check(Pallets, new[] { Path(false,"B") }, Types(),
                new Joint[0], new[] { Have("C",2) });
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual(1, result.Plan.Count);
            Verify(result.Plan[0], "C", 2, 2, 0);
        }

        [Test]
        public void SingleLoopHasOneSelfJoint()
        {
            var result = Check(Pallets, new[] { Path(true,"A") }, Types(),
                new[] { Link("A","A","z",long.MaxValue) }, new Stock[0]);
            Assert.AreEqual(Status.Shortage, result.Status);
            Assert.AreEqual(1, result.Plan.Count);
            Verify(result.Plan[0], "z", long.MaxValue, 0, long.MaxValue);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            var unknown = Check(null, null, null, null, null);
            Assert.AreEqual(Status.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Check(CargoFit.Feature.None, null, null, null, null);
            Assert.AreEqual(Status.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
            Assert.AreEqual(Status.Unknown, Check((CargoFit.Feature)128, null, null, null, null).Status);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, null, null, null, null).Status);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndPaths()
        {
            var a = Path(false,"A");
            var link = Link("A","B","x",1);
            var types = Types();
            Invalid(new Run[0], types);
            Invalid(new[] { a, a }, types);
            Invalid(new[] { Path(false) }, types);
            Invalid(new[] { Path(false," ") }, types);
            Invalid(new[] { Path(false,"a") }, types);
            Invalid(new[] { a }, new[] { types[0], types[0] });
            Invalid(new[] { a }, types, new[] { link, link });
            Invalid(new[] { a }, types, new[] { Link("A","B","x",0) });
            Invalid(new[] { a }, types, new[] { Link("A","B",null,1) });
            Invalid(new[] { a }, types, new[] { Link("A","D","x",1) });
            Invalid(new[] { a }, types, null, Have("x",-1));
            Invalid(new[] { a }, types, null, Have("x",0), Have("x",1));
            a.Id = null;
            Invalid(new[] { a }, types);
        }

        [Test]
        public void OverflowDiscardsPartialTotals()
        {
            Invalid(new[] { Path(true,"A","A") }, Types(), new[] { Link("A","A","x",long.MaxValue) });
        }

        private static void Invalid(Run[] runs, Board[] types, Joint[] links = null, params Stock[] stock)
        {
            var result = Check(Pallets, runs, types, links ?? new Joint[0], stock);
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
