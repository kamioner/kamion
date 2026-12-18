using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.KayakUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic racks, landings and yard capacities.
    public class B4706Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SharedBlockerMovesOnlyOnceEachWay()
        {
            var boats = new[] { new Boat("z", "B"), new Boat("2", "A"),
                new Boat("1", "A"), new Boat("bottom", "B") };
            var original = (Boat[])boats.Clone();
            var result = Plan(Pallets, "A", new[] { new Rack("R", boats) }, 1);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(1, result.Peak);
            CollectionAssert.AreEqual(new[] {
                ("R", Move.ToYard, "z"), ("R", Move.Deliver, "2"),
                ("R", Move.Deliver, "1"), ("R", Move.Restore, "z")
            }, result.Operations);
            CollectionAssert.AreEqual(original, boats);
        }

        [Test]
        public void RestoresBeforeNextRackAndReusesYard()
        {
            var racks = new[] {
                new Rack("a", new[] { new Boat("x", "a"), new Boat("y", "A") }),
                new Rack("Z", new[] { new Boat("X", "B"), new Boat("p", "A"),
                    new Boat("Y", "B"), new Boat("q", "A") })
            };
            var result = Plan(Pallets, "A", racks, 2);
            Assert.AreEqual(2, result.Peak);
            Assert.AreEqual("a", racks[0].Id);
            CollectionAssert.AreEqual(new[] {
                ("Z", Move.ToYard, "X"), ("Z", Move.Deliver, "p"),
                ("Z", Move.ToYard, "Y"), ("Z", Move.Deliver, "q"),
                ("Z", Move.Restore, "Y"), ("Z", Move.Restore, "X"),
                ("a", Move.ToYard, "x"), ("a", Move.Deliver, "y"), ("a", Move.Restore, "x")
            }, result.Operations);
            var shortfall = Plan(Pallets, "A", racks, 0);
            Assert.AreEqual(Outcome.InsufficientSpace, shortfall.Status);
            Assert.AreEqual(2, shortfall.Peak);
            Assert.IsNull(shortfall.Operations);
        }

        [Test]
        public void EmptyAndExposedLoadsNeedNoYard()
        {
            var racks = new[] { new Rack("R", new Boat[0]),
                new Rack("S", new[] { new Boat("1", "A"), new Boat("2", "B") }) };
            Assert.AreEqual(0, Plan(Pallets, "C", racks, 0).Operations.Count);
            var result = Plan(Pallets, "A", racks, 0);
            Assert.AreEqual(0, result.Peak);
            Assert.AreEqual(1, result.Operations.Count);
            Assert.AreEqual(0, Plan(Pallets, "A", new Rack[0], int.MaxValue).Peak);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotChecked, unknown.Status);
            Assert.IsNull(unknown.Operations);
            Assert.IsNull(unknown.Peak);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotChecked, incompatible.Status);
            Assert.IsNull(incompatible.Operations);
            Assert.IsNull(incompatible.Peak);
        }

        [Test]
        public void RejectsMalformedDefinitionsEvenBelowLastDelivery()
        {
            var boats = new[] { new Boat("b", "B"), new Boat("a", "A") };
            var rack = new Rack("r", boats);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " ", new[] { rack }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A", null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A", new[] { rack }, -1).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A", new[] { new Rack("", boats) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A", new[] { new Rack("x", null) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A", new[] { rack, new Rack("r", new Boat[0]) }).Status);
            var duplicate = Plan(Pallets, "A", new[] { rack, new Rack("s", boats) }, 0);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Operations);
            Assert.IsNull(duplicate.Peak);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A",
                new[] { new Rack("r", new[] { boats[1], new Boat("", "B") }) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "A",
                new[] { new Rack("r", new[] { new Boat("b", " ") }) }).Status);
        }
    }
}
