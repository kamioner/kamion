using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryDockChoice;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B8210Tests
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        static readonly string[] Load = { "A", "B" };

        static Dock Ramp(string id) => new Dock
        {
            Id = id, Varieties = new[] { "B", "A", "C" },
            OpenMinute = 1440, CloseMinute = 1460, QueueMinutes = 5, ServiceMinutes = 15
        };

        [Test]
        public void RequiresEveryVarietyAndFinishesAtClosing()
        {
            var free = Ramp("1");
            free.QueueMinutes = 0;
            free.Varieties = new[] { "A", "b" };
            var result = Choose(Both, 1430, Load, new[] { free, Ramp("2") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("2", result.Selection.Value.DockId);
            Assert.AreEqual(1445L, result.Selection.Value.StartMinute);
            Assert.AreEqual(1460L, result.Selection.Value.FinishMinute);
        }

        [Test]
        public void LaterArrivalAndShorterServiceWin()
        {
            var slow = Ramp("A");
            slow.QueueMinutes = 0;
            var fast = Ramp("B");
            fast.ServiceMinutes = 3;
            var result = Choose(Both, 1444, Load, new[] { slow, fast });
            Assert.AreEqual("B", result.Selection.Value.DockId);
            Assert.AreEqual(1449L, result.Selection.Value.StartMinute);
            Assert.AreEqual(1452L, result.Selection.Value.FinishMinute);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutSortingInput()
        {
            var docks = new[] { Ramp("a"), Ramp("Z") };
            for (int i = 0; i < 2; i++)
                Assert.AreEqual("Z", Choose(Both, 0, Load, docks).Selection.Value.DockId);
            Assert.AreEqual("a", docks[0].Id);
            Assert.AreEqual("B", docks[0].Varieties[0]);
            Assert.AreEqual(5L, docks[0].QueueMinutes);
            Assert.AreEqual("Z", Choose(Both, 0, Load, new[] { docks[1], docks[0] }).Selection.Value.DockId);
        }

        [Test]
        public void ClosingDuringServiceOrNoDock()
        {
            foreach (var docks in new[] { new[] { Ramp("A") }, new Dock[0] })
            {
                var result = Choose(Both, 1441, Load, docks);
                Assert.AreEqual(Outcome.Infeasible, result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void FitPrecedesValidation()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Choose(declared, -1, null, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Selection);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Check(CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible);
            Check(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidDefinitionsInvalidateWholePlan()
        {
            void Invalid(long arrival, string[] load, params Dock[] docks)
            {
                var result = Choose(Both, arrival, load, docks);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Selection);
            }
            Invalid(-1, Load, Ramp("A"));
            Invalid(0, null, Ramp("A"));
            Invalid(0, new string[0], Ramp("A"));
            Invalid(0, new[] { "A", "A" }, Ramp("A"));
            Invalid(0, Load, null);
            Invalid(0, Load, Ramp("A"), null);
            Invalid(0, Load, Ramp("A"), Ramp("A"));
            Invalid(0, Load, Ramp(" "));
            var d = Ramp("B");
            d.Varieties = new[] { "A", "A" };
            Invalid(0, Load, Ramp("A"), d);
            d.Varieties = new string[] { null };
            Invalid(0, Load, d);
            d = Ramp("B");
            d.OpenMinute = d.CloseMinute;
            Invalid(0, Load, d);
            d.OpenMinute = -1;
            Invalid(0, Load, d);
            d = Ramp("B");
            d.QueueMinutes = -1;
            Invalid(0, Load, d);
            d.QueueMinutes = 0;
            d.ServiceMinutes = 0;
            Invalid(0, Load, d);
        }

        [Test]
        public void LastRepresentableMinuteAndOverflow()
        {
            var d = Ramp("A");
            d.CloseMinute = long.MaxValue;
            var docks = new[] { d };
            Assert.AreEqual(long.MaxValue, Choose(Both, long.MaxValue - 20, Load, docks).Selection.Value.FinishMinute);
            Assert.AreEqual(Outcome.InvalidData, Choose(Both, long.MaxValue - 19, Load, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Both, long.MaxValue, Load, docks).Status);
        }
    }
}
