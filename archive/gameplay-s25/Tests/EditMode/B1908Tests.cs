using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CrateReturnWindow;

namespace Game.Tests.EditMode
{
    public class B1908Tests
    {
        // WORKING_VALUE
        private static readonly Interval[] Empty = new Interval[0];

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Find(null, -1, 0, 0, 0, 0, 0, null, null).Status);
            Assert.AreEqual(Outcome.Unknown, Find((F)8, 0, 1, 1, 0, 1, 0, Empty, Empty).Status);
            Assert.AreEqual(Outcome.Incompatible, Find(F.None, -1, 0, 0, 0, 0, 0, null, null).Status);
        }

        [Test]
        public void OverlappingBreaksLeaveExactlyEnoughTime()
        {
            var hours = new[] { new Interval(15, 30), new Interval(5, 15) };
            var pauses = new[] { new Interval(14, 20), new Interval(12, 16) };
            var r = Find(F.Pallets, 10, 4, 4, 2, 2, 150, hours, pauses);
            Assert.AreEqual(Outcome.Scheduled, r.Status);
            Assert.AreEqual(20, r.Start);
            Assert.AreEqual(10, r.WaitSeconds);
            Assert.AreEqual(30, r.End);
            Assert.AreEqual(150, r.AmountGrosze);
            Assert.AreEqual(15, hours[0].Start);
            Assert.AreEqual(14, pauses[0].Start);

            hours[0] = new Interval(15, 29);
            r = Find(F.Pallets, 10, 4, 4, 2, 2, 150, hours, pauses);
            Assert.AreEqual(Outcome.NoSlot, r.Status);
            Assert.IsNull(r.WaitSeconds);
            Assert.IsNull(r.End);
            Assert.IsNull(r.AmountGrosze);
        }

        [Test]
        public void TouchingOpeningsAllowFinishAtBreakStart()
        {
            var hours = new[] { new Interval(15, 25), new Interval(5, 15) };
            var r = Find(F.Pallets, 10, 4, 4, 2, 2, 0, hours, new[] { new Interval(20, 25) });
            Assert.AreEqual(0, r.WaitSeconds);
            Assert.AreEqual(20, r.End);
        }

        [Test]
        public void RejectsBadInputAndAvoidsWrapping()
        {
            var h = new[] { new Interval(0, long.MaxValue) };
            Assert.AreEqual(Outcome.Invalid, Find(F.Pallets, 10, 4, 3, 2, 2, 0, h, Empty).Status);
            Assert.AreEqual(Outcome.Invalid, Find(F.Pallets, 10, 4, 4, 2, 2, 0, h,
                new[] { new Interval(9, 9) }).Status);
            Assert.AreEqual(Outcome.Overflow, Find(F.Pallets, 10, 4, 4, 2, long.MaxValue, 0, h, Empty).Status);
            Assert.AreEqual(Outcome.Overflow, Find(F.Pallets, 10, 4, 4, long.MaxValue, 1, 0, h, Empty).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(F.Pallets, long.MaxValue - 1, 1, 1, 0, 2, 0, h, Empty).Status);
        }
    }
}
