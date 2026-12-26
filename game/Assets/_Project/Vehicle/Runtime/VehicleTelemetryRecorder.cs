using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Telemetry;
using Game.Vehicle.Physics;
using UnityEngine;

namespace Game.Vehicle.Runtime
{
    /// <summary>
    /// Per-fixed-step vehicle telemetry CSV (docs/04 §4) written to
    /// persistentDataPath/telemetry/drive-&lt;timestamp&gt;.csv. Column names match the .NET physics runner
    /// (tools/physics-runner/Sim/Telemetry.cs) so tools/telemetry/plot.py works on Unity recordings too.
    /// Recording is a toggle; rows are buffered and formatted without per-step allocations.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class VehicleTelemetryRecorder : MonoBehaviour
    {
        public VehicleBody body;
        CsvRecorder m_Csv;
        TrailerModel m_RecTrailer;

        public bool IsRecording => m_Csv != null;
        public string CurrentFile => m_Csv?.FilePath;
        public long RowsWritten => m_Csv != null ? m_Csv.RowsWritten : 0;
        public static string TelemetryDirectory => Path.Combine(Game.Core.GameDataPath.Root, "telemetry");
        /// <summary>Distance along the scripted route (m) for the route_s column; NaN-free 0 when not driving a route.</summary>
        public Func<float> RouteProgress;

        public void Toggle() { if (IsRecording) StopRecording(); else StartRecording(); }

        public void StartRecording()
        {
            if (IsRecording || body == null || !body.Initialized) return;
            var m = body.Model;
            var cols = new List<string>
            {
                "t", "x", "y", "z", "speed_kmh", "v_fwd", "a_long", "a_lat", "yaw_rate_dps", "heading_deg", "pitch_deg", "roll_deg",
                "throttle_in", "brake_in", "steer_in", "parking_in", "throttle_eff", "brake_demand", "parking_state", "hill_hold",
                "rpm", "gear", "amt_state", "clutch_cmd", "engine_torque", "clutch_torque", "boost", "asr_factor",
                "steer_angle_deg", "handwheel_deg", "aligning_torque", "cab_pitch_deg", "cab_roll_deg",
                // Stage 2 (runner names): endurance brakes, air, coupling.
                "retarder_lever", "engine_brake_torque", "retarder_torque", "air_supply_bar", "air_front_bar", "air_rear_bar",
                "air_trailer_res_bar", "low_air_warning", "articulation_deg", "kingpin_fz", "kingpin_fx", "fifth_wheel_err_mm",
                "coupled", "trailer_x", "trailer_z", "landing_gear_load",
            };
            foreach (var w in m.Wheels)
            {
                string n = w.Name;
                cols.AddRange(new[] { n + "_fz", n + "_fx", n + "_fy", n + "_slip", n + "_alpha_deg", n + "_comp", n + "_omega",
                    n + "_brake_t", n + "_abs", n + "_drive_t", n + "_tire_defl", n + "_contact", n + "_surface" });
            }
            m_RecTrailer = body.Trailer != null ? body.Trailer.Model : null;
            if (m_RecTrailer != null)
                foreach (var w in m_RecTrailer.Wheels)
                {
                    string n = w.Name;
                    cols.AddRange(new[] { n + "_fz", n + "_fx", n + "_fy", n + "_slip", n + "_alpha_deg", n + "_comp", n + "_omega",
                        n + "_brake_t", n + "_abs", n + "_drive_t", n + "_tire_defl", n + "_contact", n + "_surface" });
                }
            cols.AddRange(new[] { "axle0_load", "axle1_load", "trailer_axles_load", "step_us", "frame_ms" });
            // Body velocity (world) for per-step |dv| jolt analysis on the phone, and the route progress (autopilot=route).
            cols.AddRange(new[] { "vel_x", "vel_y", "vel_z", "route_s" });
            cols.AddRange(new[] { "hud_speed_kmh", "speed_limiter_factor", "overrun_brake_active", "engine_brake_cmd", "retarder_cmd" });
            var build = BuildInfo.Current;
            string file = Path.Combine(TelemetryDirectory, "drive-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".csv");
            string trailer = (body.Model.Def.id + "," + build.ShortLabel).Replace("\n", "");
            // Spread formatting ~190 columns per step across frames while recording at 100 Hz.
            m_Csv = new CsvRecorder(file, cols.ToArray(), "config_id,commit", trailer, rowCapacity: 4);
            Debug.Log($"[TELEMETRY] recording → {file}");
        }

        public void StopRecording()
        {
            if (m_Csv == null) return;
            string f = m_Csv.FilePath;
            long rows = m_Csv.RowsWritten;
            m_Csv.Dispose();
            m_Csv = null;
            Debug.Log($"[TELEMETRY] stopped, {rows} rows (+buffer) → {f}");
        }

        void FixedUpdate()
        {
            if (m_Csv == null || body == null || !body.Initialized) return;
            // A retry or the next load rebuilds the trailer. Start a new series with
            // its own wheel columns and clock, keeping the driver's recording choice.
            if (!ReferenceEquals(body.Trailer != null ? body.Trailer.Model : null, m_RecTrailer))
            {
                StopRecording();
                StartRecording();
                if (!IsRecording) return;
            }
            Record();
        }

        void Record()
        {
            var m = body.Model;
            var rb = body.Body;
            var r = m_Csv.Row;
            int i = 0;
            Vector3 p = rb.position;
            Vector3 fwd = rb.rotation * Vector3.forward, right = rb.rotation * Vector3.right;
            var inp = body.Input;
            r[i++] = m.Time; r[i++] = p.x; r[i++] = p.y; r[i++] = p.z;
            r[i++] = rb.linearVelocity.magnitude * 3.6; r[i++] = m.SpeedForward; r[i++] = m.LocalAcceleration.z; r[i++] = m.LocalAcceleration.x;
            r[i++] = m.YawRate * MathUtil.Rad2Deg; r[i++] = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            r[i++] = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg; r[i++] = Mathf.Asin(Mathf.Clamp(right.y, -1f, 1f)) * Mathf.Rad2Deg;
            r[i++] = inp.Throttle; r[i++] = inp.Brake; r[i++] = inp.Steer; r[i++] = inp.ParkingBrake ? 1 : 0;
            r[i++] = m.ThrottleDemand; r[i++] = m.BrakeDemand; r[i++] = m.ParkingBrakeState; r[i++] = m.HillHoldActive ? 1 : 0;
            r[i++] = m.Engine.Rpm; r[i++] = m.Amt.Gear; r[i++] = (int)m.Amt.State; r[i++] = m.Amt.ClutchCommand;
            r[i++] = m.EngineTorque; r[i++] = m.ClutchTorque; r[i++] = m.Engine.Boost; r[i++] = m.AsrFactor;
            r[i++] = m.Steering.Angle * MathUtil.Rad2Deg; r[i++] = m.Steering.HandwheelDeg; r[i++] = m.AligningTorqueTotal;
            r[i++] = m.Cab.Pitch * MathUtil.Rad2Deg; r[i++] = m.Cab.Roll * MathUtil.Rad2Deg;
            var air = m.Air;
            var tr = m_RecTrailer;
            var fw = body.Combination.FifthWheel;
            r[i++] = inp.RetarderLever; r[i++] = m.Engine.EngineBrakeTorque; r[i++] = m.Retarder.Torque;
            r[i++] = air.Supply; r[i++] = air.Front; r[i++] = air.Rear; r[i++] = tr != null ? tr.Brakes.Reservoir : 0; r[i++] = air.LowPressureWarning ? 1 : 0;
            r[i++] = tr != null ? fw.Articulation * MathUtil.Rad2Deg : 0; r[i++] = tr != null ? fw.KingpinLoadLocal.y : 0; r[i++] = tr != null ? fw.KingpinLoadLocal.z : 0;
            r[i++] = tr != null && fw.Coupled ? fw.PositionError * 1000 : 0; r[i++] = fw.Coupled ? 1 : 0;
            Vector3 tp = body.Trailer != null ? body.Trailer.Body.position : Vector3.zero;
            r[i++] = tp.x; r[i++] = tp.z; r[i++] = tr != null ? tr.LandingGearLoad : 0;
            double a0 = 0, a1 = 0, at = 0;
            var wheels = m.Wheels;
            for (int k = 0; k < wheels.Length; k++)
            {
                var w = wheels[k];
                r[i++] = w.Fz; r[i++] = w.Fx; r[i++] = w.Fy; r[i++] = w.SlipRatio; r[i++] = w.SlipAngle * MathUtil.Rad2Deg;
                r[i++] = w.Compression; r[i++] = w.Omega; r[i++] = w.BrakeTorque; r[i++] = w.AbsFactor; r[i++] = w.DriveTorque;
                r[i++] = w.TireDeflection; r[i++] = w.Contact ? 1 : 0; r[i++] = w.SurfaceId;
                if (w.AxleIndex == 0) a0 += w.Fz; else a1 += w.Fz;
            }
            if (tr != null)
            {
                var tw = tr.Wheels;
                for (int k = 0; k < tw.Length; k++)
                {
                    var w = tw[k];
                    r[i++] = w.Fz; r[i++] = w.Fx; r[i++] = w.Fy; r[i++] = w.SlipRatio; r[i++] = w.SlipAngle * MathUtil.Rad2Deg;
                    r[i++] = w.Compression; r[i++] = w.Omega; r[i++] = w.BrakeTorque; r[i++] = w.AbsFactor; r[i++] = w.DriveTorque;
                    r[i++] = w.TireDeflection; r[i++] = w.Contact ? 1 : 0; r[i++] = w.SurfaceId;
                    at += w.Fz;
                }
            }
            r[i++] = a0; r[i++] = a1; r[i++] = at; r[i++] = body.LastStepMicros; r[i++] = Time.unscaledDeltaTime * 1000.0;
            Vector3 v = rb.linearVelocity;
            r[i++] = v.x; r[i++] = v.y; r[i++] = v.z; r[i++] = RouteProgress != null ? RouteProgress() : 0f;
            r[i++] = body.HudSpeedKmh; r[i++] = m.SpeedLimiterFactor; r[i++] = m.OverrunBrakeActive ? 1 : 0;
            r[i++] = m.EngineBrakeCommand; r[i++] = m.RetarderCommand;
            m_Csv.CommitRow();
        }

        void OnApplicationPause(bool paused) { if (paused) m_Csv?.Flush(); }
        void OnDestroy() => StopRecording();
    }
}
