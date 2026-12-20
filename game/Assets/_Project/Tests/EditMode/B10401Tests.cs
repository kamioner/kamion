using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PetanqueBouleSpecMatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B10401Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Court A = new Court("A", 1, 70, 75, 650, 700);
        private static readonly Boule Good = new Boule("a", 70, 650);

        [Test]
        public void ExactAllocationAndRejections()
        {
            var courts = new[] { new Court("B", 1, 70, 70, 650, 650), A };
            var stock = new[] { new Boule("z", 76, 701, true), new Boule("d", 69, 650),
                new Boule("c", 70, 649), new Boule("b", 75, 699), Good, new Boule("e", 70, 650, true) };
            var result = Match(Pallets, courts, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(2, result.Courts.Count);
            var first = result.Courts[0];
            var second = result.Courts[1];
            Assert.AreEqual("A", first.Id);
            Assert.AreEqual("B", second.Id);
            Assert.AreEqual(new[] { "b" }, first.Assigned);
            Assert.AreEqual(new[] { "a" }, second.Assigned);
            Assert.AreEqual(0, first.Missing);
            Assert.AreEqual(0, second.Missing);
            var both = Reason.Diameter | Reason.Mass;
            Assert.AreEqual(new[] { ("c", Reason.Mass), ("d", Reason.Diameter),
                ("e", Reason.Damaged), ("z", both | Reason.Damaged) }, first.Rejected);
            Assert.AreEqual(new[] { ("b", both), ("c", Reason.Mass), ("d", Reason.Diameter),
                ("e", Reason.Damaged), ("z", both | Reason.Damaged) }, second.Rejected);
        }

        [Test]
        public void UpperMassLimitCoversDemand()
        {
            var result = Match(Pallets, new[] { A }, new[] { new Boule("x", 75, 700), new Boule("y", 75, 701) });
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(new[] { "x" }, result.Courts[0].Assigned);
            Assert.AreEqual(new[] { ("y", Reason.Mass) }, result.Courts[0].Rejected);
        }

        [Test]
        public void ShortageDoesNotOverflowOrReuseStock()
        {
            var result = Match(Pallets, new[] { new Court("B", int.MaxValue, 70, 75, 650, 700), A },
                new[] { Good });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0, result.Courts[0].Missing);
            Assert.AreEqual(int.MaxValue, result.Courts[1].Missing);
            Assert.IsEmpty(result.Courts[1].Assigned);
            Assert.IsEmpty(result.Courts[1].Rejected);
        }

        [Test]
        public void InvalidInput()
        {
            var stock = new[] { Good };
            var courts = new[] { A };
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, null, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, courts, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { A, A }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, courts, new[] { Good, Good }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, courts, new[] { new Boule(" ", 70, 650) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, courts, new[] { new Boule("x", 0, 650) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, courts, new[] { new Boule("x", 70, -1) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { new Court("A", -1, 70, 75, 650, 700) }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { new Court("A", 1, 76, 75, 650, 700) }, stock).Status);
            var reversed = Match(Pallets, new[] { new Court("A", 1, 70, 75, 701, 700) }, stock);
            Assert.AreEqual(Outcome.InvalidData, reversed.Status);
            Assert.IsNull(reversed.Courts);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Courts);
            var denied = Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Verdict);
            Assert.IsNull(denied.Status);
            Assert.IsNull(denied.Courts);
        }

        [Test]
        public void RepeatableOrdinalTiesWithoutMutation()
        {
            var courts = new[] { new Court("B", 0, 70, 75, 650, 700), A };
            var stock = new[] { Good, new Boule("Z", 70, 650) };
            var first = Match(Pallets, courts, stock);
            var second = Match(Pallets, courts, stock);
            Assert.AreEqual(new[] { "Z" }, first.Courts[0].Assigned);
            Assert.AreEqual(first.Courts[0].Assigned, second.Courts[0].Assigned);
            Assert.IsEmpty(second.Courts[0].Rejected);
            Assert.IsEmpty(second.Courts[1].Assigned);
            Assert.AreEqual("B", courts[0].Id);
            Assert.AreEqual("a", stock[0].Id);
        }
    }
}
