using Game.Vehicle.Physics;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = Game.Gameplay.DrivingLabLayout;

namespace Game.Gameplay
{
    // DrivingLab is authored directly in world XZ. A trailer backing north faces south,
    // so the driver's left is positive X. Keep both paths across steering reversals.
    public sealed class ReverseTrace : MonoBehaviour
    {
        public sealed class Attempt
        {
            // Centre lines of the paint in DrivingLabSceneBuilder.
            const float Offset = 1.65f, End = L.DockFaceZ - 0.5f, Start = End - L.DockGuideLength;
            const float Still = 0.05f; // WORKING_VALUE, m/s
            readonly (Vector2 left, Vector2 right)[] path = new (Vector2, Vector2)[2048]; // WORKING_VALUE rolling history
            public int Count { get; private set; }
            public int Bay { get; private set; }
            public int Side { get; private set; } // -1 left, +1 right
            public Vector2 Hit { get; private set; }
            public string Result { get; private set; }
            int next;
            bool reversing;

            public (Vector2 left, Vector2 right) Sample(int index)
            {
                if ((uint)index >= Count) throw new System.ArgumentOutOfRangeException(nameof(index));
                return path[(next - Count + index + path.Length) % path.Length];
            }

            public void Reset()
            {
                next = Count = Bay = Side = 0;
                Hit = default;
                Result = null;
                reversing = false;
            }

            public void Step(Vector2 left, Vector2 right, float speed)
            {
                var centre = (left + right) * 0.5f;
                if (speed > Still || centre.y < Start - L.DockBayPitch || centre.y > L.DockFaceZ ||
                    centre.x < L.DockBay0X - L.DockBayPitch ||
                    centre.x > L.DockBay0X + L.DockBays * L.DockBayPitch)
                {
                    Reset();
                    return;
                }
                if (Mathf.Abs(speed) <= Still)
                {
                    if (!reversing) return;
                }
                else reversing = true;

                if (Count == 0)
                    Bay = 1 + Mathf.Clamp(Mathf.RoundToInt((centre.x - L.DockBay0X) / L.DockBayPitch), 0, L.DockBays - 1);
                else if (Side == 0)
                {
                    var previous = Sample(Count - 1);
                    float earliest = float.PositiveInfinity;
                    Check(previous.left, left, -1, ref earliest);
                    Check(previous.right, right, 1, ref earliest);
                }
                path[next] = (left, right);
                next = (next + 1) % path.Length;
                Count = Mathf.Min(Count + 1, path.Length);
                if (Mathf.Abs(speed) > Still) { Result = null; return; }
                reversing = false;
                if (Mathf.Max(left.y, right.y) < Start && Side == 0) return;
                Result = Side == 0 ? $"Rampa {Bay} · bez przekroczeń"
                    : $"Rampa {Bay} · {(Side < 0 ? "lewa" : "prawa")} linia · {L.DockFaceZ - Hit.y:F1} m od rampy";
            }

            void Check(Vector2 a, Vector2 b, int side, ref float earliest)
            {
                float x = L.DockBay0X + (Bay - 1) * L.DockBayPitch - side * Offset;
                // Touching is allowed. Leaving from the line counts at t=0.
                if ((a.x - x) * side < 0 || (b.x - x) * side >= 0) return;
                float t = (x - a.x) / (b.x - a.x);
                float z = Mathf.Lerp(a.y, b.y, t);
                if (z < Start || z > End || t >= earliest) return;
                earliest = t;
                Side = side;
                Hit = new Vector2(x, z);
            }
        }

        public static Vector3 Rear(TrailerModel model, int side)
        {
            foreach (var box in model.Def.bodyBoxes)
                if (box.name == "Body")
                    return new Vector3((float)(box.center.x + side * box.size.x / 2),
                        (float)(box.center.y - box.size.y / 2), (float)(box.center.z - box.size.z / 2));
            throw new System.InvalidOperationException("Trailer has no Body box");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != L.SceneName) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var lab = root.GetComponentInChildren<DrivingLabBootstrap>(true);
                if (lab != null && !lab.TryGetComponent<ReverseTrace>(out _))
                    lab.gameObject.AddComponent<ReverseTrace>();
            }
        }

        readonly Attempt attempt = new Attempt();
        DrivingLabBootstrap lab;
        TrailerModel current;
        Vector3 left, right;
        string shown;

        void Awake() => lab = GetComponent<DrivingLabBootstrap>();

        void FixedUpdate()
        {
            var model = lab.trailer != null && lab.vehicle != null && lab.vehicle.Coupled ? lab.trailer.Model : null;
            if (model != current)
            {
                attempt.Reset();
                current = model;
                if (model != null)
                {
                    left = Rear(model, -1);
                    right = Rear(model, 1);
                }
            }
            if (model != null)
            {
                var body = lab.trailer.Body;
                var rotation = body.rotation;
                var position = body.position;
                Vector3 a = position + rotation * left, b = position + rotation * right;
                attempt.Step(new Vector2(a.x, a.z), new Vector2(b.x, b.z), (float)model.SpeedForward);
            }
            if (shown == attempt.Result) return;
            if (attempt.Result != null) lab.ShowStatus(attempt.Result);
            else if (lab.StatusText == shown) lab.ShowStatus("", 0);
            shown = attempt.Result;
        }
    }
}
