using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotatoWeighTickets;
using static Game.Gameplay.PotatoWeighTickets.Direction;
using static Game.Gameplay.PotatoWeighTickets.Status;

namespace Game.Tests.EditMode
{
    public class B3909Tests
    {
        // WORKING_VALUE: synthetic weighings in kg and simulation minutes.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Ticket In = new Ticket("A", "K", "V", Entry, 10, 29000);
        static readonly Ticket Out = new Ticket("B", "K", "V", Exit, 20, 12000);

        static void Expect(Result result, Status state, long? kg = null)
        {
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(kg, result.UnloadedKg);
        }

        static Result Read(params Ticket[] tickets) => Check("K", "V", Pallets, tickets);

        [Test]
        public void MatchesOnlyRequestedKeyWithoutReordering()
        {
            var data = new[] { Out, new Ticket("C", "k", "V", Entry, 1, 2),
                new Ticket("D", "K", "v", Exit, 2, 1), In };
            var before = (Ticket[])data.Clone();
            Expect(Read(data), Matched, 17000);
            CollectionAssert.AreEqual(before, data);
            Expect(Read(In, Out), Matched, 17000);
        }

        [Test]
        public void Missing()
        {
            Expect(Read(), MissingPair);
            Expect(Read(In), MissingPair);
            Expect(Read(Out), MissingPair);
        }

        [Test]
        public void RepeatedEvents()
        {
            var second = new Ticket("C", "K", "V", Entry, 10, 29000);
            var last = new Ticket("D", "K", "V", Exit, 20, 12000);
            Expect(Read(second, Out, In), DoubleEntry);
            Expect(Read(last, In, Out), DoubleExit);
            Expect(Read(In, second, Out, last), DoubleEntry);
            Expect(Read(last, Out, second, In), DoubleEntry);
        }

        [Test]
        public void TimeAndOrdinalTies()
        {
            Expect(Read(In, new Ticket("Z", "K", "V", Exit, 9, 1)), ExitBeforeEntry);
            var same = new Ticket("a", "K", "V", Exit, 10, 29000);
            Expect(Read(same, In), Matched, 0);
            Expect(Read(same, new Ticket("b", "K", "V", Entry, 10, 29000)), ExitBeforeEntry);
        }

        [Test]
        public void MassBounds()
        {
            Expect(Read(In, new Ticket("Z", "K", "V", Exit, 11, 29001)), MassIncrease);
            Expect(Read(new Ticket("Z", "K", "V", Entry, 0, long.MaxValue),
                new Ticket("A", "K", "V", Exit, long.MaxValue, 0)), Matched, long.MaxValue);
        }

        [Test]
        public void FeatureGate()
        {
            Expect(Check("K", "V", null, null), Unknown);
            Expect(Check("K", "V", (CargoFit.Feature)128, new[] { In, Out }), Unknown);
            Expect(Check("K", "V", CargoFit.Feature.None, new[] { In, Out }), Incompatible);
            Expect(Check("K", "V", Pallets | CargoFit.Feature.LooseBulk, new[] { In, Out }), Matched, 17000);
        }

        [Test]
        public void InvalidRegister()
        {
            Expect(Read(null), InvalidData);
            Expect(Read(In, In), InvalidData);
            Expect(Read(In, Out, new Ticket("A", "X", "Y", Exit, 1, 2)), InvalidData);
            Expect(Read(new Ticket(" ", "K", "V", Entry, 0, 0)), InvalidData);
            Expect(Read(new Ticket("C", null, "V", Entry, 0, 0)), InvalidData);
            Expect(Read(new Ticket("C", "K", "", Entry, 0, 0)), InvalidData);
            Expect(Read(new Ticket("C", "K", "V", (Direction)9, 0, 0)), InvalidData);
            Expect(Read(new Ticket("C", "K", "V", Exit, -1, 0)), InvalidData);
            Expect(Read(new Ticket("C", "K", "V", Entry, 0, long.MinValue)), InvalidData);
            Expect(Check("", "V", Pallets, new[] { In }), InvalidData);
            Expect(Check("K", " ", Pallets, new[] { Out }), InvalidData);
        }
    }
}
