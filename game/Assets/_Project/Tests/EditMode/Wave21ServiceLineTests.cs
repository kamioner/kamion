using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave21ServiceLineTests
    {
        [Test]
        public void StepAndRelease_TravelInAxleOrder_AtBothRates()
        {
            var coarse = Measure(100);
            var fine = Measure(200);
            for (int edge = 0; edge < 2; edge++)
            for (int i = 1; i < coarse.GetLength(1); i++)
            {
                Assert.Greater(coarse[edge, i], coarse[edge, i - 1]);
                Assert.Greater(fine[edge, i], fine[edge, i - 1]);
                double lag = coarse[edge, i] - coarse[edge, 0];
                double refined = fine[edge, i] - fine[edge, 0];
                Assert.That(refined, Is.EqualTo(lag).Within(0.002)); // WORKING_VALUE [s]
            }
        }

        // WORKING_VALUE: charged, level bench, no load modulation, 60% step at 1 s, release at 3 s.
        static double[,] Measure(int hz)
        {
            var data = VehicleDataAsset.LoadDefault();
            var x = data.CreateModel();
            var y = data.CreateTrailer();
            x.InitParking(false);
            y.Brakes.InitSpringChambers(y.Group);
            x.Air.LoadSensingEnabled = y.Brakes.LoadSensingEnabled = false;
            double dt = 1.0 / hz;
            int count = 1 + y.Group.Axles.Length;
            Assert.Greater(count, 2);
            var edges = new double[2, count];
            var previous = new double[count];
            for (int n = 0; n < 6 * hz; n++)
            {
                double demand = n >= hz && n < 3 * hz ? 0.6 : 0;
                x.Air.Update(dt, 0, false, demand, false, true, x.Group);
                x.Air.ChargeTrailer(ref y.Brakes.Reservoir, y.Brakes.VolumeL, dt);
                y.Brakes.Update(dt, x.Air.TrailerSupplyLine, x.Air.TrailerControlLine, y.Group);
                for (int j = 0; j < 4; j++)
                {
                    x.Air.UpdateChambers(dt / 4, x.Group);
                    y.Brakes.UpdateChambers(dt / 4, y.Group);
                    double elapsed = (n + (j + 1) / 4.0) * dt - 1;
                    foreach (var w in y.Wheels)
                    {
                        if (elapsed > ServiceLine.DelaySeconds(w.Axle.positionZ)) continue;
                        Assert.AreEqual(0, w.LinePressure);
                        Assert.AreEqual(0, w.ChamberPressure);
                        Assert.AreEqual(0, w.BrakeTorque);
                    }
                }
                for (int i = 0; i < count; i++)
                {
                    var w = i == 0 ? x.Wheels[0] : y.Wheels[2 * (i - 1)];
                    double p = w.ChamberPressure;
                    // Both definitions start producing service torque at 0.4 bar.
                    if ((previous[i] > 0.4) != (w.BrakeTorque > 0))
                    {
                        int edge = w.BrakeTorque > 0 ? 0 : 1;
                        Assert.AreEqual(0, edges[edge, i], "Repeated edge");
                        edges[edge, i] = (n + (0.4 - previous[i]) / (p - previous[i])) * dt;
                    }
                    previous[i] = p;
                }
            }
            Assert.Greater(edges[0, 0], 1);
            Assert.Greater(edges[1, 0], 3);
            return edges;
        }

        [Test]
        public void RedLineLoss_BypassesTransport_AndParkedInitSeedsPilot()
        {
            var y = VehicleDataAsset.LoadDefault().CreateTrailer();
            var b = y.Brakes;
            b.LoadSensingEnabled = false;
            b.InitServiceChambers(y.Group, 3);
            double p = y.Wheels[0].ChamberPressure;
            b.Update(0.01, 8, 0, y.Group);
            b.UpdateChambers(0.01, y.Group);
            Assert.AreEqual(p, y.Wheels[0].ChamberPressure, 1e-9);
            b.Update(0.01, 0, 0, y.Group);
            b.UpdateChambers(0.01, y.Group);
            Assert.Greater(y.Wheels[0].ChamberPressure, p);
        }
    }
}
