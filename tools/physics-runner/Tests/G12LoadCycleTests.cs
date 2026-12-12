using System;
using System.Linq;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class G12LoadCycleTests(ITestOutputHelper output)
    {
        [Fact]
        public void FlatPark_EmptyLaden40Empty_BalancesWeightAndRestoresEachAxle()
        {
            var empty = Suites.Find("park_flat_5min_comb@empty");
            var s = ScenarioRunner.Setup(empty, new RunOptions());
            var driver = ScenarioRunner.CreateDriver(empty, s, out _);
            double tare = s.Tractor.MassProps.Mass + s.Trailer.Mass;
            const double g = 9.81;
            const double toleranceN = g; // Stage2 static balance: 1 kg equivalent.

            void ChangeCargo(Scenario preset)
            {
                s.Combo.SetCargo(ScenarioRunner.CargoFor(preset, s.Tractor));
                var old = s.TrailerBody;
                s.TrailerBody = new RigidBody6Dof(s.Trailer.MassProps)
                {
                    Position = old.Position, Rotation = old.Rotation, Velocity = Vec3.Zero
                };
            }

            static double[] Axles(WheelState[] wheels) => wheels.GroupBy(w => w.AxleIndex)
                .OrderBy(a => a.Key).Select(a => a.Sum(w => w.Fz)).ToArray();

            double[] Measure(string phase, double expectedKg)
            {
                const double dt = 0.01;
                for (int i = 0; i < 40 / dt; i++)
                {
                    var input = driver.Update(i * dt, dt, s);
                    s.Combo.Step(dt, s.Body.State, s.TrailerBody.State, input, s.Ground);
                    ScenarioRunner.StepBodies(s, dt);
                }

                // Only tyre reactions are external to the coupled combination.
                var loads = Axles(s.Tractor.Wheels).Concat(Axles(s.Trailer.Wheels)).ToArray();
                double mass = s.Tractor.MassProps.Mass + s.Trailer.Mass;
                double residual = loads.Sum() - mass * g;
                output.WriteLine($"{phase} {mass:F2} kg, Fz [{string.Join(", ", loads.Select(n => n.ToString("F3")))}] N, sum(Fz)-mg = {residual:F6} N");

                Assert.Equal(expectedKg, mass, 6);
                Assert.InRange(s.Combo.FifthWheel.KingpinLoadLocal.y / s.Combo.StaticKingpinLoad, 0.97, 1.03);
                Assert.True(s.Combo.FifthWheel.PositionError < 0.005);
                Assert.True(s.Body.Velocity.Magnitude < 0.01 && s.TrailerBody.Velocity.Magnitude < 0.01);
                Assert.InRange(Math.Abs(residual), 0, toleranceN);
                return loads;
            }

            var before = Measure("empty", tare);
            ChangeCargo(Suites.Find("park_flat_5min_comb@laden40"));
            Measure("laden40", 40000);
            ChangeCargo(empty);
            var after = Measure("empty again", tare);
            // WORKING_VALUE: 0.3% per axle, one tenth of the Stage2 kingpin allowance.
            const double returnTolerance = 0.003;
            Assert.Equal(5, before.Length);
            Assert.Equal(before.Length, after.Length);
            for (int i = 0; i < before.Length; i++)
            {
                double delta = after[i] - before[i];
                output.WriteLine($"Axle {i + 1}: {delta:F3} N ({delta / before[i]:P3})");
                Assert.InRange(Math.Abs(delta), 0, before[i] * returnTolerance);
            }
        }
    }
}
