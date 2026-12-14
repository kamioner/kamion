using Game.Vehicle.Physics;
using NUnit.Framework;

namespace Game.Tests
{
    public class Regression070Tests
    {
        [Test]
        public void ChooseLaunchGear_DropsAcrossUphillThresholdAndReturnsOnFlat()
        {
            // WORKING_VALUE: synthetic gearbox with a usable fourth gear above the launch cap.
            var gearbox = new GearboxDefinition
            {
                forwardRatios = new[] { 12.0, 9.0, 6.0, 4.0 },
                maxLaunchGear = 3
            };
            const double massKg = 40000, radiusM = 0.5, torqueNm = 2000, finalDrive = 3.0;
            var amt = new AmtController(gearbox, finalDrive);
            int cap = gearbox.maxLaunchGear;

            // Solve the AMT launch force balance for sin(grade) at the capped gear.
            double forceN = torqueNm * 0.6 * gearbox.forwardRatios[cap - 1]
                * finalDrive * gearbox.efficiency / radiusM;
            double threshold = forceN / (massKg * 9.81 * 2.5) - 0.012;
            const double delta = 1e-6; // WORKING_VALUE: avoid equality at the floating-point boundary.
            Assert.That(threshold, Is.GreaterThan(delta));

            int Choose(double gradeSin) => amt.ChooseLaunchGear(massKg, gradeSin, radiusM, torqueNm);
            int flat = Choose(0);
            Assert.That(flat, Is.EqualTo(cap));
            Assert.That(Choose(threshold - delta), Is.EqualTo(flat));
            Assert.That(Choose(threshold + delta), Is.EqualTo(cap - 1));
            Assert.That(Choose(0), Is.EqualTo(flat));
        }
    }
}
