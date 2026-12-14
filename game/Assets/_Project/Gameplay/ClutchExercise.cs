using System;
using Game.Vehicle.Physics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    // VehicleBody (-50) has finished both solo and combination steps by now.
    [DefaultExecutionOrder(100)]
    public sealed class ClutchExercise : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        static void Attach(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != DrivingLabLayout.SceneName) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var lab = root.GetComponentInChildren<DrivingLabBootstrap>();
                if (!lab || lab.GetComponent<ClutchExercise>()) continue;
                lab.gameObject.AddComponent<ClutchExercise>()._lab = lab;
                return;
            }
        }

        public enum Phase { Ready, Creep, Stop, Done }

        public readonly struct Result
        {
            public readonly double EnergyJ, PeakC;
            public Result(double energy, double peak) { EnergyJ = energy; PeakC = peak; }
            public override string ToString() => $"ΔE {EnergyJ:F1} J   •   maks. {PeakC:F2} °C";
        }

        public sealed class Trial
        {
            // WORKING_VALUE: equal uninterrupted observation windows and speed limits.
            public const double Seconds = 3;
            public Phase Stage { get; private set; }
            public Result Creep { get; private set; }
            public Result Stop { get; private set; }
            public Result Total { get; private set; }
            public double Elapsed { get; private set; }

            AmtController _amt;
            double _lastTime, _baseline, _start, _peak;

            public void Begin(AmtController amt, double time)
            {
                _amt = amt;
                _lastTime = time;
                _baseline = _start = amt.ClutchEnergyJ;
                _peak = amt.ClutchTempC;
                Total = new Result(0, _peak);
                Creep = Stop = default;
                Elapsed = 0;
                Stage = Phase.Creep;
            }

            public void Observe(AmtController amt, double time, double kmh, DriverInput input)
            {
                if (Stage == Phase.Ready || Stage == Phase.Done) return;
                if (_amt != amt || time < _lastTime)
                {
                    Begin(amt, time);
                    return;
                }
                if (time == _lastTime) return;
                double dt = time - _lastTime;
                _lastTime = time;
                double energy = amt.ClutchEnergyJ, temp = amt.ClutchTempC;
                Total = new Result(energy - _baseline, Math.Max(Total.PeakC, temp));
                bool valid = Stage == Phase.Creep
                    ? kmh > 0.1 && kmh <= 5 && amt.Gear > 0 && !input.ParkingBrake &&
                      input.Brake == 0 && input.Throttle >= 0.02 && input.Throttle < amt.Def.creepPedal
                    : Math.Abs(kmh) <= 0.1 && input.Throttle == 0 && (input.ParkingBrake || input.Brake > 0);
                if (valid)
                {
                    Elapsed += dt;
                    _peak = Math.Max(_peak, temp);
                    if (Elapsed + 1e-9 < Seconds) return;
                    var result = new Result(energy - _start, _peak);
                    if (Stage == Phase.Creep)
                    {
                        Creep = result;
                        Stage = Phase.Stop;
                    }
                    else
                    {
                        Stop = result;
                        Stage = Phase.Done;
                    }
                }
                Elapsed = 0;
                _start = energy;
                _peak = temp;
            }
        }

        DrivingLabBootstrap _lab;
        Trial _trial = new Trial();

        void FixedUpdate()
        {
            if (!_lab || !_lab.vehicle) return;
            var body = _lab.vehicle;
            if (body.Initialized) _trial.Observe(body.Model.Amt, body.SimTime, body.SpeedKmh, body.Input);
        }

        void OnGUI()
        {
            if (!_lab || !_lab.vehicle || !_lab.vehicle.Initialized) return;
            var body = _lab.vehicle;
            var stage = _trial.Stage;
            var old = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 640f, Screen.height / 420f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float center = Screen.width / scale / 2;
            if (stage == Phase.Ready)
            {
                if (GUI.Button(new Rect(center - 75, 58, 150, 32), "Trening sprzęgła"))
                    _trial.Begin(body.Model.Amt, body.SimTime);
            }
            else
            {
                string message = stage == Phase.Done
                    ? $"Pełzanie   {_trial.Creep}\nPostój   {_trial.Stop}\nCała próba z hamowaniem   {_trial.Total}"
                    : (stage == Phase.Creep
                        ? $"D • lekki gaz (od 2% do poniżej {body.Model.Amt.Def.creepPedal:P0}) • do 5 km/h"
                        : "Zatrzymaj się • puść gaz i trzymaj hamulec") +
                      $"\n{_trial.Elapsed:F1} / {Trial.Seconds} s";
                GUI.Box(new Rect(center - 180, 58, 360, 65), message);
                if (GUI.Button(new Rect(center - 110, 125, 108, 32), "Ponów"))
                    _trial.Begin(body.Model.Amt, body.SimTime);
                if (GUI.Button(new Rect(center + 2, 125, 108, 32), "Zamknij")) _trial = new Trial();
            }
            GUI.matrix = old;
        }
    }
}

