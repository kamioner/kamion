using System;
using System.Collections;
using System.IO;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class Wave23B610Tests
    {
        // WORKING_VALUE: straight synthetic fixture, spacing, timings and rest threshold.
        const int Seed = 107, Warmup = 250, Pulse = 250, Window = 8 * Pulse;
        const float Rest = 0.01f;
        static readonly double Dt = FollowingController.Tick;
        Scene scene;

        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => Vector2.up * s;
        }

        sealed class Meter
        {
            double speed, sum;
            int samples, count;
            public double Acceleration, Jerk, Peak;
            public double Rms => Math.Sqrt(sum / count);

            public void Add(double v, bool measure)
            {
                double a = samples > 0 ? (v - speed) / Dt : double.NaN;
                Jerk = samples > 1 ? (a - Acceleration) / Dt : double.NaN;
                speed = v;
                Acceleration = a;
                samples++;
                if (!measure) return;
                sum += Jerk * Jerk;
                Peak = Math.Max(Peak, Math.Abs(Jerk));
                count++;
            }
        }

        [Test]
        public void ConstantSpeedAndOneTickSpeedPulse()
        {
            var meter = new Meter();
            meter.Add(4, false);
            meter.Add(4, false);
            meter.Add(4, true);
            Assert.AreEqual(0, meter.Rms);
            Assert.AreEqual(0, meter.Peak);
            double unit = 1 / (Dt * Dt);
            meter.Add(5, true);
            Assert.That(meter.Jerk, Is.EqualTo(unit).Within(unit * 1e-10));
            meter.Add(4, true);
            Assert.That(meter.Jerk, Is.EqualTo(-2 * unit).Within(unit * 1e-10));
            meter.Add(4, true);
            Assert.That(meter.Peak, Is.EqualTo(2 * unit).Within(unit * 1e-10));
            Assert.That(meter.Rms, Is.EqualTo(Math.Sqrt(1.5) * unit).Within(unit * 1e-10));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator CompareStops()
        {
            string dir = Path.Combine(Application.dataPath, "../../artifacts/g23-szarpanie-s25");
            Directory.CreateDirectory(dir);
            using var csv = new StreamWriter(Path.Combine(dir, "samples.csv"));
            csv.WriteLine("case,seed,tick,time_s,measure,stopLeader,head_mps,head_mps2,head_mps3,tail_mps,tail_mps2,tail_mps3");
            var single = Run(false, csv);
            yield return SceneManager.UnloadSceneAsync(scene);
            var series = Run(true, csv);
            Compare("head", single.head, series.head);
            Compare("tail", single.tail, series.tail);
        }

        static void Compare(string id, Meter before, Meter after)
        {
            string ratio = before.Rms == 0 ? "NA" : FormattableString.Invariant($"{after.Rms / before.Rms:R}");
            Debug.Log(FormattableString.Invariant($"B610 {id} m/s³ single RMS={before.Rms:R} peak={before.Peak:R} series RMS={after.Rms:R} peak={after.Peak:R} delta={after.Rms - before.Rms:R} ratio={ratio}"));
        }

        (Meter head, Meter tail) Run(bool series, TextWriter csv)
        {
            string name = series ? "series" : "single";
            scene = SceneManager.CreateScene(nameof(Wave23B610Tests) + name,
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane();
            var random = new System.Random(Seed);
            var bodies = new TrafficBody[3];
            float s = 0;
            for (int i = 0; i < bodies.Length; i++)
            {
                var profile = i == 1 ? TrafficProfiles.Van : TrafficProfiles.Car;
                var obj = new GameObject($"Vehicle {i}");
                SceneManager.MoveGameObjectToScene(obj, scene);
                obj.transform.position = Vector3.forward * s;
                obj.AddComponent<BoxCollider>().size = new Vector3(profile.Width, profile.Height, profile.Length);
                bodies[i] = new TrafficBody(obj.AddComponent<Rigidbody>(), profile, lane);
                s += 17 + (float)random.NextDouble();
            }

            var column = new TrafficColumn(lane, bodies);
            var head = new Meter();
            var tail = new Meter();
            head.Add(bodies[2].Speed, false);
            tail.Add(bodies[0].Speed, false);
            int commands = 0, stops = 0;
            for (int tick = 0; tick < Warmup + Window; tick++)
            {
                int elapsed = tick - Warmup;
                bool measure = elapsed >= 0;
                bool stop = measure && (series ? elapsed < 5 * Pulse && elapsed / Pulse % 2 == 0 : elapsed < 3 * Pulse);
                if (stop) commands++;
                float previous = bodies[2].Speed;
                column.Step(stop, (float)FollowingController.Tick);
                Assert.That(column[2].LeaderId, Is.EqualTo(-1));
                Assert.That(Math.Min(column[0].Gap, column[1].Gap), Is.Positive);
                physics.Simulate((float)Dt);
                float h = bodies[2].Speed, t = bodies[0].Speed;
                if (stop && previous >= Rest && h < Rest) stops++;
                head.Add(h, measure);
                tail.Add(t, measure);
                csv.WriteLine(FormattableString.Invariant($"{name},{Seed},{tick},{(tick + 1) * Dt:R},{measure},{stop},{h:G9},{head.Acceleration:R},{head.Jerk:R},{t:G9},{tail.Acceleration:R},{tail.Jerk:R}"));
            }
            Assert.AreEqual(3 * Pulse, commands);
            Assert.AreEqual(series ? 3 : 1, stops);
            Assert.That(double.IsFinite(head.Rms) && double.IsFinite(tail.Rms));
            return (head, tail);
        }
    }
}
