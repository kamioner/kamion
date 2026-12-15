using System.Collections;
using System.IO;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class Wave24B611Tests
{
    // WORKING_VALUE: synthetic straight queue, metres and fixed controller ticks.
    const int Count = 3, Release = 20, Shift = Release + 10, End = Shift + 50;
    static readonly Vector3 Offset = new Vector3(64, 0, -32);
    // At |coordinate| < 128 m one float ULP is at most 2^-17 m.
    // Allow four ULPs per tick for two integrated positions and bumper projections.
    const float DistanceTolerance = 4f * (End - Shift + 1) / 131072f;
    enum Run { Control, All, MiddleOnly }

    sealed class Lane : TrafficBody.IAxis
    {
        public Vector2 Origin;
        public float Project(Vector2 point) => (point - Origin).y;
        public Vector2 Point(float station) => Origin + Vector2.up * station;
    }

    struct Sample
    {
        public int Leader;
        public float Gap, Station, Speed;
        public bool Open => Leader == -1;
    }

    [UnityTest]
    public IEnumerator QueueKeepsSpacingAcrossOriginShift()
    {
        var reference = new Sample[End + 1, Count];
        string dir = System.Environment.GetEnvironmentVariable("B611_OUTPUT") ??
            Path.Combine(Application.dataPath, "..", "..", "artifacts", "g24-przesuniecie-s25");
        Directory.CreateDirectory(dir);
        using var csv = new StreamWriter(Path.Combine(dir, "queue.csv"));
        csv.WriteLine("Run,Tick,Id,Phase,LeaderId,OpenRoad,Gap,Station,Speed");
        foreach (Run run in System.Enum.GetValues(typeof(Run)))
        {
            var scene = SceneManager.CreateScene("B611-" + run,
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            AsyncOperation unload;
            try
            {
                Simulate(scene, run, reference, csv);
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }
    }

    static void Simulate(Scene scene, Run run, Sample[,] reference, StreamWriter csv)
    {
        var physics = scene.GetPhysicsScene();
        var lane = new Lane();
        var cars = new TrafficBody[Count];
        var rigid = new Rigidbody[Count];
        var profile = TrafficProfiles.Car;
        float dt = (float)FollowingController.Tick;
        for (int id = 0; id < Count; id++)
        {
            var go = new GameObject("B611-" + id);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = Vector3.back * (id * (profile.Length + (float)FollowingController.Clearance));
            rigid[id] = go.AddComponent<Rigidbody>();
            rigid[id].useGravity = false;
            rigid[id].sleepThreshold = 0;
            cars[id] = new TrafficBody(rigid[id], profile, lane);
        }

        var column = new TrafficColumn(lane, cars);
        for (int tick = 0; tick <= End; tick++)
        {
            if (tick == Shift)
            {
                Assert.That(cars[0].Speed, Is.Positive);
                if (run == Run.All) lane.Origin += new Vector2(Offset.x, Offset.z);
                for (int i = 0; i < Count; i++)
                {
                    if (run != Run.All && !(run == Run.MiddleOnly && i == 1)) continue;
                    var rb = rigid[i];
                    var velocity = rb.linearVelocity;
                    var angular = rb.angularVelocity;
                    rb.position += Offset;
                    rb.linearVelocity = velocity;
                    rb.angularVelocity = angular;
                }
            }

            Physics.SyncTransforms();
            column.Step(tick < Release);
            string phase = tick < Shift ? "before" : "after";
            for (int id = 0; id < Count; id++)
            {
                var s = new Sample { Leader = column[id].LeaderId, Gap = column[id].Gap,
                    Station = cars[id].Station, Speed = cars[id].Speed };
                string gap = s.Open ? "" : s.Gap.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                csv.WriteLine(System.FormattableString.Invariant($"{run},{tick},{id},{phase},{s.Leader},{s.Open},{gap},{s.Station:R},{s.Speed:R}"));
                Assert.That(float.IsPositiveInfinity(s.Gap), Is.EqualTo(s.Open));
                if (run == Run.Control)
                {
                    Assert.That(s.Leader, Is.EqualTo(id - 1));
                    Assert.That(s.Gap, Is.Positive);
                    if (tick == Release) Assert.That(s.Speed, Is.Zero);
                    reference[tick, id] = s;
                }
                else if (run == Run.All || tick < Shift)
                {
                    var r = reference[tick, id];
                    string key = $"{run} tick={tick} id={id}";
                    Assert.That(s.Leader, Is.EqualTo(r.Leader), key);
                    if (!s.Open) Assert.That(s.Gap, Is.EqualTo(r.Gap).Within(DistanceTolerance), key);
                    Assert.That(s.Station, Is.EqualTo(r.Station).Within(DistanceTolerance), key);
                    // A one-step speed correction may consume the distance error in dt.
                    Assert.That(s.Speed, Is.EqualTo(r.Speed).Within(DistanceTolerance / dt), key);
                }
                else if (tick == Shift && id == 1)
                {
                    Assert.That(Mathf.Abs(s.Gap - reference[tick, id].Gap), Is.GreaterThan(DistanceTolerance));
                }
            }
            if (tick < End) physics.Simulate(dt);
        }
    }
}
