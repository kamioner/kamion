using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave30B836Tests
    {
        // WORKING_VALUE: fixed axle speed, ideal engine synchronization, downhill grade.
        const double Dt = 0.01, GradeSin = -0.035, InitialRpm = 1450;
        const int StartGear = 10, MaxSteps = 300;

        static void Step(VehicleModel truck, DriverInput command, double axle)
        {
            truck.Amt.EngineBrakeRequest = true;
            truck.Amt.Update(Dt, command, axle * truck.WheelRadiusRef, axle, truck.Engine,
                truck.TotalMass, GradeSin, truck.WheelRadiusRef);
        }

        [TestCase(true, 9)]
        [TestCase(false, 9)]
        [TestCase(true, 11)]
        [TestCase(false, 11)]
        public void ReturnToAutoUsesEngagedGear(bool duringShift, int requestedGear)
        {
            var data = VehicleDataAsset.LoadDefault();
            var truck = data.CreateModel();
            var amt = truck.Amt;
            double finalDrive = truck.Def.driveline.finalDriveRatio;
            double axle = InitialRpm * MathUtil.RpmToRadS / (amt.GearRatio(StartGear) * finalDrive);
            double speed = axle * truck.WheelRadiusRef;
            truck.InitializeMoving(speed, StartGear);
            TestContext.WriteLine("WORKING_VALUE step source state gearBefore gearAfter target shifts rpm");
            for (int i = 0; i < MaxSteps; i++)
            {
                var state = amt.State;
                int gear = amt.Gear;
                var input = new DriverInput
                {
                    Selector = GearSelector.Drive, RetarderLever = 1,
                    ManualMode = i == 1 || (i > 1 && !duringShift && state != AmtState.Drive),
                    ShiftDown = i == 1 && requestedGear < StartGear,
                    ShiftUp = i == 1 && requestedGear > StartGear
                };
                if (state == AmtState.ShiftSync)
                    truck.Engine.Omega = axle * amt.GearRatio(requestedGear) * finalDrive;

                var command = DescentHold.Apply(input, truck, true);
                string source = input.ShiftDown ? "driver-down" : input.ShiftUp ? "driver-up" :
                    input.ManualMode ? "driver" : command.ManualMode ? "hold" : "auto";
                Step(truck, command, axle);
                TestContext.WriteLine($"{i} {source} {state} {gear} {amt.Gear} {amt.TargetGear} {amt.ShiftCount} {truck.Engine.Rpm}");
                if (i == 0)
                {
                    Assert.IsTrue(command.ManualMode);
                    Assert.AreEqual(0, amt.ShiftCount);
                    continue;
                }

                Assert.AreEqual(1, amt.ShiftCount);
                Assert.AreEqual(requestedGear, amt.TargetGear);
                if (i == 1 || state != AmtState.Drive)
                {
                    Assert.AreEqual(input, command);
                    Assert.AreEqual(input.ManualMode, amt.Manual);
                    continue;
                }

                Assert.AreEqual(requestedGear, gear);
                var control = data.CreateModel();
                control.InitializeMoving(speed, gear);
                var reference = DescentHold.Apply(input, control, true);
                Step(control, reference, axle);
                TestContext.WriteLine($"control gear={gear} hold={reference.ManualMode} target={control.Amt.TargetGear}");
                Assert.AreEqual(requestedGear > StartGear, reference.ManualMode);
                Assert.AreEqual(reference, command);
                Assert.AreEqual(control.Amt.State, amt.State);
                Assert.AreEqual(control.Amt.Gear, amt.Gear);
                Assert.AreEqual(control.Amt.TargetGear, amt.TargetGear);
                return;
            }
            Assert.Fail("Shift did not return to Drive.");
        }
    }
}
