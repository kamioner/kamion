using System.Collections;
using System.IO;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    public sealed class Wave27ContactProbe : MonoBehaviour
    {
        public int Contacts;
        void OnCollisionEnter(Collision hit) => Contacts += hit.contactCount;
        void OnCollisionStay(Collision hit) => Contacts += hit.contactCount;
    }

    public sealed class Wave27B709Tests
    {
        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 point) => point.y;
            public Vector2 Point(float station) => new Vector2(0, station);
        }

        // WORKING_VALUE: straight entrance at z=0, trial timing, spacing and tolerances.
        const int Count = 4, Brake = 50, Release = 650, End = 1350;
        const float Gap = 16, Rest = 0.01f, Dt = (float)FollowingController.Tick;
        Scene scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.IsValid()) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Entrance(bool stop)
        {
            string run = stop ? "stop" : "continuous";
            scene = SceneManager.CreateScene("B709-" + run, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane();
            var cars = new TrafficBody[Count];
            var probes = new Wave27ContactProbe[Count];
            var minimum = new float[Count];
            var reaction = new int[Count];
            var restart = new float[Count];
            // WORKING_VALUE: 10 m approach then approximately 12.4 m of braking.
            float centre = -22.4f;
            float rear = 0;
            for (int i = 0; i < Count; i++)
            {
                var profile = TrafficProfiles.Car;
                if (i == 0)
                {
                    // TrafficBody accepts rigid profiles only. Preserve the straight
                    // combination's full envelope, mass and longitudinal limits.
                    profile = TrafficProfiles.Truck;
                    profile.Type = TrafficProfiles.Kind.RegionalBus;
                    profile.Drawbar = profile.TrailerFront = 0;
                }
                else centre = rear - Gap - profile.Length / 2;
                rear = centre - profile.Length / 2;
                var go = new GameObject(i == 0 ? "Player" : $"Follower {i}");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.position = Vector3.forward * centre;
                go.AddComponent<BoxCollider>().size = new Vector3(profile.Width, profile.Height, profile.Length);
                probes[i] = go.AddComponent<Wave27ContactProbe>();
                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.linearVelocity = Vector3.forward * (float)FollowingController.Cruise;
                cars[i] = new TrafficBody(rb, profile, lane);
                minimum[i] = float.PositiveInfinity;
            }

            var column = new TrafficColumn(lane, cars);
            string dir = Path.Combine(Application.dataPath, "../../artifacts/g27-wjazd-s25");
            Directory.CreateDirectory(dir);
            using var log = new StreamWriter(Path.Combine(dir, run + ".csv"));
            log.WriteLine("tick,time_s,id,LeaderId,Gap_m,speed_m_s,z_m,contacts");
            for (int tick = 0; tick <= End; tick++)
            {
                // Step samples the completed physics tick before scheduling new forces.
                column.Step(stop && tick >= Brake && tick < Release, (float)FollowingController.Tick);
                for (int i = 0; i < Count; i++)
                {
                    var obs = column[i];
                    var car = cars[i];
                    int contacts = probes[i].Contacts;
                    probes[i].Contacts = 0;
                    log.WriteLine(System.FormattableString.Invariant(
                        $"{tick},{tick * FollowingController.Tick:F2},{i},{obs.LeaderId},{obs.Gap:R},{car.Speed:R},{car.Station:R},{contacts}"));
                    Assert.AreEqual(0, contacts);
                    Assert.AreEqual(i - 1, obs.LeaderId);
                    if (i > 0)
                    {
                        if (tick == 0) Assert.That(obs.Gap, Is.EqualTo(Gap).Within(0.001f));
                        Assert.Greater(obs.Gap, 0);
                        minimum[i] = Mathf.Min(minimum[i], obs.Gap);
                    }
                    if (!stop || tick <= Brake)
                        Assert.That(car.Speed, Is.EqualTo(FollowingController.Cruise).Within(Rest));
                    if (tick > Brake && tick <= Release && reaction[i] == 0 &&
                        car.Speed < FollowingController.Cruise - Rest)
                        reaction[i] = tick - Brake;
                    if (tick == Release)
                    {
                        restart[i] = car.Station;
                        if (stop)
                        {
                            Assert.Greater(reaction[i], 0);
                            Assert.Less(car.Speed, Rest);
                            if (i == 0) Assert.Less(Mathf.Abs(car.Station), 0.1f);
                        }
                    }
                }
                if (tick < End) physics.Simulate(Dt);
            }
            for (int i = 0; i < Count; i++)
            {
                float progress = cars[i].Station - restart[i];
                Debug.Log($"B709 {run} id={i} minGap={minimum[i]:F4} brakeTicks={reaction[i]} progress={progress:F2}");
                Assert.Greater(progress, Gap);
                Assert.Greater(cars[i].Speed, Rest);
                Assert.Greater(cars[i].Station, 0);
            }
        }
    }
}
