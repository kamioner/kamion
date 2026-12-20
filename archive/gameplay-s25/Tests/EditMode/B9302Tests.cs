using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RegattaBuoyCrate;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional shipment, all masses in grams.
    public class B9302Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void SeparatesColorsAndAppliesBothLimits()
        {
            var input = new[] { new Buoy("z", "B", 2), new Buoy("b", "A", 6),
                new Buoy("a", "A", 6), new Buoy("y", "B", 2), new Buoy("x", "B", 2) };
            var r = Pack(P, input, 2, 3, 13);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Status.Packed, r.State);
            Assert.AreEqual(4, r.Result.Count);
            Assert.AreEqual(18L, r.Result.NetG);
            Assert.AreEqual(30L, r.Result.GrossG);
            var c = r.Result.Crates;
            Assert.AreEqual("A", c[0].ColorId);
            Assert.AreEqual("a", c[0].BuoyIds[0]);
            Assert.AreEqual("b", c[1].BuoyIds[0]);
            Assert.AreEqual(9L, c[0].GrossG);
            Assert.AreEqual(9L, c[1].GrossG);
            Assert.AreEqual("B", c[2].ColorId);
            Assert.AreEqual("x,y", string.Join(",", c[2].BuoyIds));
            Assert.AreEqual(4L, c[2].NetG);
            Assert.AreEqual(7L, c[2].GrossG);
            Assert.AreEqual("z", c[3].BuoyIds[0]);
            Assert.AreEqual(5L, c[3].GrossG);
        }

        [Test]
        public void BeatsFirstFitDecreasing()
        {
            var r = Pack(P, new[] { new Buoy("a", "R", 6), new Buoy("b", "R", 5),
                new Buoy("c", "R", 3), new Buoy("d", "R", 2),
                new Buoy("e", "R", 2), new Buoy("f", "R", 2) }, 3, 1, 11);
            Assert.AreEqual(2, r.Result.Count);
            Assert.AreEqual("a,d,e", string.Join(",", r.Result.Crates[0].BuoyIds));
            Assert.AreEqual("b,c,f", string.Join(",", r.Result.Crates[1].BuoyIds));
            Assert.AreEqual(22L, r.Result.GrossG);
        }

        [Test]
        public void OneGramOverWithTareRejectsEntireLoad()
        {
            var input = new[] { new Buoy("a", "A", 1), new Buoy("b", "B", 9) };
            var r = Pack(P, input, 2, 2, 10);
            Assert.AreEqual(Status.Infeasible, r.State);
            Assert.IsNull(r.Result);
            Assert.AreEqual(11L, Pack(P, input, 2, 2, 11).Result.Crates[1].GrossG);
        }

        [Test]
        public void ChecksPalletsBeforeValidation()
        {
            var unknown = Pack(null, null, 0, -1, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Result);
            var other = Pack(CargoFit.Feature.LooseBulk, null, 0, -1, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, other.Fit);
            Assert.AreEqual(Status.Blocked, other.State);
            Assert.IsNull(other.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Pack((CargoFit.Feature)9, null, 0, 0, 0).Fit);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var b = new Buoy("a", "R", 1);
            Assert.AreEqual(Status.Invalid, Pack(P, null, 1, 0, 1).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { b }, 0, 0, 1).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { b }, 1, -1, 1).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { b }, 1, 0, 0).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { b, new Buoy("a", "B", 2) }, 1, 0, 1).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { new Buoy(" ", "R", 1) }, 1, 0, 1).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { new Buoy("a", null, 1) }, 1, 0, 1).State);
            Assert.AreEqual(Status.Invalid, Pack(P, new[] { new Buoy("a", "R", 0) }, 1, 0, 1).State);
        }

        [Test]
        public void ChecksNetAndGrossOverflow()
        {
            var input = new[] { new Buoy("a", "R", long.MaxValue), new Buoy("b", "R", 1) };
            Assert.AreEqual(Status.Invalid, Pack(P, input, 2, 0, long.MaxValue).State);
            input[0] = new Buoy("a", "R", long.MaxValue - 2);
            var r = Pack(P, input, 1, 1, long.MaxValue);
            Assert.AreEqual(Status.Invalid, r.State);
            Assert.IsNull(r.Result);
            Assert.AreEqual(long.MaxValue, Pack(P, input, 2, 1, long.MaxValue).Result.GrossG);
        }

        [Test]
        public void RepeatableOrdinalTiesWithoutMutation()
        {
            var input = new[] { new Buoy("a", "R", 1), new Buoy("Z", "R", 1) };
            var first = Pack(P, input, 2, 0, 2).Result;
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("Z", input[1].Id);
            System.Array.Reverse(input);
            var second = Pack(P, input, 2, 0, 2).Result;
            Assert.AreEqual("Z,a", string.Join(",", first.Crates[0].BuoyIds));
            Assert.AreEqual("Z,a", string.Join(",", second.Crates[0].BuoyIds));
            Assert.AreEqual(first.GrossG, second.GrossG);
        }

        [Test]
        public void EmptyShipmentNeedsNoTare()
        {
            var r = Pack(P, new Buoy[0], 1, 2, 3);
            Assert.AreEqual(0, r.Result.Count);
            Assert.AreEqual(0L, r.Result.GrossG);
        }
    }
}
