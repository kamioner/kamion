using System;
using System.Collections.Generic;
using Game.Vehicle.Physics;

namespace PhysicsRunner.Sim
{
    /// <summary>Scalar metrics over a recorded run. Names are referenced from scenario JSON checks.</summary>
    public static class Metrics
    {
        public static double Compute(RunResult r, string name, double arg, double from, double to = 0)
        {
            var s = r.Samples;
            if (s.Count == 0) return double.NaN;
            int i0 = IndexAt(r, from);
            int i1 = to > 0 ? IndexAt(r, to) : s.Count - 1;
            switch (name)
            {
                case "drift_m":
                    return (s[i1].Pos - s[i0].Pos).Magnitude;
                case "creep_m":
                {
                    // Displacement in the ground plane (vehicle forward / right at 'from'): creep, without the
                    // vertical settling of the levelled air suspension.
                    Vec3 d = s[i1].Pos - s[i0].Pos;
                    double a = Vec3.Dot(d, s[i0].Fwd), b = Vec3.Dot(d, s[i0].Right);
                    return Math.Sqrt(a * a + b * b);
                }
                case "trailer_creep_m":
                {
                    Vec3 d = s[i1].TrailerPos - s[i0].TrailerPos;
                    double a = Vec3.Dot(d, s[i0].Fwd), b = Vec3.Dot(d, s[i0].Right);
                    return Math.Sqrt(a * a + b * b);
                }
                case "trailer_drift_m":
                    return (s[i1].TrailerPos - s[i0].TrailerPos).Magnitude;
                case "max_speed_after_ms":
                {
                    double m = 0;
                    for (int i = i0; i <= i1; i++) m = Math.Max(m, Math.Max(s[i].Vel.Magnitude, s[i].TrailerVel.Magnitude));
                    return m;
                }
                case "rollback_m":
                {
                    Vec3 p0 = s[i0].Pos;
                    // Measure backwards along the tractor's forward axis at the start of the check window.
                    Vec3 forward = s[i0].Fwd;
                    double worst = 0;
                    for (int i = i0; i <= i1; i++) worst = Math.Max(worst, -Vec3.Dot(s[i].Pos - p0, forward));
                    return worst;
                }
                case "launch_rollback_m":
                {
                    // Measure against the starting heading in plan view. Lateral drift and suspension
                    // settling do not count as rollback, including when the truck never pulls forward.
                    Vec3 forward = Vec3.ProjectOnPlane(s[0].Fwd, Vec3.Up).Normalized;
                    Vec3 start = s[i0].Pos;
                    double worst = 0;
                    for (int i = i0; i <= i1; i++) worst = Math.Max(worst, -Vec3.Dot(s[i].Pos - start, forward));
                    return worst;
                }
                case "hsa_release_time_s":
                case "hsa_release_speed_kmh":
                case "hsa_release_left_kn":
                case "hsa_release_right_kn":
                case "hsa_release_left_minus_right_kn":
                    for (int i = Math.Max(1, i0); i <= i1; i++)
                    {
                        var release = s[i];
                        if (release.T < from - 1e-9 || (to > 0 && release.T > to + 1e-9)) continue;
                        if (!s[i - 1].HillHoldActive || release.HillHoldActive || release.BrakeIn >= 0.05) continue;
                        return name switch
                        {
                            "hsa_release_time_s" => release.T,
                            "hsa_release_speed_kmh" => release.SpeedFwd * 3.6,
                            "hsa_release_left_kn" => release.LeftFz / 1000,
                            "hsa_release_right_kn" => release.RightFz / 1000,
                            _ => (release.LeftFz - release.RightFz) / 1000,
                        };
                    }
                    return double.NaN;
                case "time_to_kmh":
                {
                    double tStart = double.NaN;
                    for (int i = 0; i < s.Count; i++) if (s[i].ThrottleIn > 0.01) { tStart = s[i].T - r.Dt; break; }
                    if (double.IsNaN(tStart)) return double.NaN;
                    for (int i = 1; i < s.Count; i++)
                    {
                        double v1 = Math.Abs(s[i].SpeedFwd) * 3.6;
                        if (v1 >= arg)
                        {
                            double v0 = Math.Abs(s[i - 1].SpeedFwd) * 3.6;
                            double f = v1 > v0 ? (arg - v0) / (v1 - v0) : 0;
                            return s[i - 1].T + f * (s[i].T - s[i - 1].T) - tStart;
                        }
                    }
                    return double.NaN;
                }
                case "max_speed_kmh": return Max(s, i0, i1, x => x.SpeedFwd * 3.6);
                case "min_speed_kmh": return Min(s, i0, i1, x => x.SpeedFwd * 3.6);
                case "mean_speed_kmh": return Mean(s, i0, i1, x => x.SpeedFwd * 3.6);
                case "speed_range_kmh": return Max(s, i0, i1, x => x.SpeedFwd * 3.6) - Min(s, i0, i1, x => x.SpeedFwd * 3.6);
                case "brake_start_speed_kmh":
                case "brake_start_clutch_cmd":
                {
                    int ib = FirstBrake(s);
                    if (ib < 1) return double.NaN;
                    // Telemetry is post-step: take the speed before the brake acts and the clutch command
                    // from the first braking step, after the AMT has processed the driver's selector.
                    return name == "brake_start_speed_kmh" ? Math.Abs(s[ib - 1].SpeedFwd) * 3.6 : s[ib].ClutchCmd;
                }
                case "stop_distance_m":
                case "mfdd_ms2":
                {
                    // IndexAt rounds up. Brake windows may use only onset and stop samples inside their bounds.
                    if (s[i0].T < from - 1e-9) return double.NaN;
                    if (to > 0 && s[i1].T > to + 1e-9) i1--;
                    int ib = from == 0 && to <= 0 ? FirstBrake(s) : FirstBrakeOnset(s, i0, i1);
                    if (ib < 0) return double.NaN;
                    var beforeBrake = s[Math.Max(ib - 1, 0)]; // Telemetry is post-step.
                    double v0 = Math.Abs(beforeBrake.SpeedFwd);
                    if (v0 < 0.05) return double.NaN;

                    int stop = -1;
                    for (int i = ib; i <= i1; i++)
                    {
                        if (i > ib && IsBrakeOnset(s, i)) break;
                        if (Math.Abs(s[i].SpeedFwd) < 0.05) { stop = i; break; }
                    }
                    if (stop < 0) return double.NaN;
                    if (name == "stop_distance_m") return (s[stop].Pos - beforeBrake.Pos).Magnitude;

                    // Mean fully developed deceleration, UN R13 Annex 4 definition: between 0.8 v0 and 0.1 v0.
                    double vb = 0.8 * v0, ve = 0.1 * v0;
                    int ia = -1, ie = -1;
                    for (int i = ib; i <= stop; i++)
                    {
                        double v = Math.Abs(s[i].SpeedFwd);
                        if (ia < 0 && v <= vb) ia = i;
                        if (v <= ve) { ie = i; break; }
                    }
                    if (ia < 0 || ie <= ia) return double.NaN;
                    double sd = (s[ie].Pos - s[ia].Pos).Magnitude;
                    double va = Math.Abs(s[ia].SpeedFwd), vE = Math.Abs(s[ie].SpeedFwd);
                    return sd > 0 ? (va * va - vE * vE) / (2 * sd) : double.NaN;
                }
                case "max_lateral_deviation_m":
                {
                    int ib = FirstBrake(s);
                    if (ib < 0) ib = i0;
                    Vec3 p0 = s[ib].Pos;
                    Vec3 dir = s[ib].Vel.Normalized;
                    double m = 0;
                    for (int i = ib; i <= i1; i++)
                    {
                        Vec3 d = s[i].Pos - p0;
                        Vec3 lat = d - dir * Vec3.Dot(d, dir);
                        m = Math.Max(m, new Vec3(lat.x, 0, lat.z).Magnitude);
                    }
                    return m;
                }
                case "radius_mean_m": return Mean(s, i0, i1, x => HorizDist(x.Pos, r.CircleCenter));
                case "radius_error_m": return Max(s, i0, i1, x => Math.Abs(HorizDist(x.Pos, r.CircleCenter) - r.CircleRadius));
                case "trailer_offtracking_m":
                    // Rear-axle-group path radius of the trailer minus the tractor rear-axle radius (positive = inside).
                    return Mean(s, i0, i1, x => HorizDist(x.Pos, r.CircleCenter)) - Mean(s, i0, i1, x => HorizDist(x.TrailerAxlePos, r.CircleCenter));
                // ---------------- swept path / turning ring (Directive 96/53/EC Annex I 1.5, ADR 0280) ----------------
                // Circle centre = least-squares (Kasa) fit of the tractor rear-axle path over the window (steady state),
                // body = scenario "envelope" rectangles of tractor and trailer in plan view.
                case "swept_outer_radius_m": return Swept(r, i0, i1).outer;
                case "swept_inner_radius_m": return Swept(r, i0, i1).inner;
                case "swept_ring_width_m": { var w = Swept(r, i0, i1); return w.outer - w.inner; }
                case "swept_fit_rms_m": return Swept(r, i0, i1).rms;
                case "steer_angle_deg": return Mean(s, i0, i1, x => x.SteerAngle) * MathUtil.Rad2Deg;
                case "steer_vs_ackermann":
                {
                    double mean = Mean(s, i0, i1, x => x.SteerAngle);
                    double kin = Math.Atan(arg / r.CircleRadius);
                    return Math.Abs(mean) / kin;
                }
                case "lat_accel_ms2": return Math.Abs(Mean(s, i0, i1, x => x.LatAccel));
                case "max_lat_accel_ms2": return Max(s, i0, i1, x => Math.Abs(x.LatAccel));
                case "yaw_rate_mean_dps": return Mean(s, i0, i1, x => x.YawRate) * MathUtil.Rad2Deg;
                case "lateral_displacement_m": return s[i1].Pos.x - s[i0].Pos.x;
                case "max_dv_step_ms":
                {
                    double m = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++)
                    {
                        m = Math.Max(m, (s[i].Vel - s[i - 1].Vel).Magnitude);
                        if (s[i].HasTrailer) m = Math.Max(m, (s[i].TrailerVel - s[i - 1].TrailerVel).Magnitude);
                    }
                    return m;
                }
                case "max_pos_jump_m":
                {
                    double m = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++)
                    {
                        m = Math.Max(m, ((s[i].ComPos - s[i - 1].ComPos) - s[i].Vel * r.SampleDt).Magnitude);
                        if (s[i].HasTrailer) m = Math.Max(m, ((s[i].TrailerComPos - s[i - 1].TrailerComPos) - s[i].TrailerVel * r.SampleDt).Magnitude);
                    }
                    return m;
                }
                case "max_fz_ratio": return Max(s, i0, i1, x => x.MaxFzRatio);
                case "min_rpm": return Min(s, i0, i1, x => x.Rpm);
                case "max_rpm": return Max(s, i0, i1, x => x.Rpm);
                case "max_rpm_in_gear":
                {
                    // Highest engine speed while driving (clutch closed, Drive state) in gears <= arg.
                    double m = 0;
                    for (int i = i0; i <= i1; i++) if (s[i].AmtState == (int)AmtState.Drive && s[i].Gear > 0 && s[i].Gear <= arg) m = Math.Max(m, s[i].Rpm);
                    return m;
                }
                case "stalled":
                {
                    for (int i = i0; i <= i1; i++) if (s[i].Stalled) return 1;
                    return 0;
                }
                case "max_abs_roll_deg": return Max(s, i0, i1, x => Math.Abs(x.Roll)) * MathUtil.Rad2Deg;
                // Signed peak of the tractor body pitch asin(fwd.y), nose up + (same definition as KerbStrikeParityTests
                // PitchMaxDeg, the Unity-runner parity reference; ADR 0228 r4).
                case "max_pitch_deg": return Max(s, i0, i1, x => x.Pitch) * MathUtil.Rad2Deg;
                case "max_trailer_roll_deg": return Max(s, i0, i1, x => Math.Abs(x.TrailerRoll)) * MathUtil.Rad2Deg;
                case "final_z_m": return s[i1].Pos.z;
                case "final_gear": return s[i1].Gear;
                case "max_gear": return Max(s, i0, i1, x => x.Gear);
                case "shift_count": return r.ShiftCount;
                case "downshift_count":
                {
                    // Engaged forward gear lower than the previous engaged forward gear (neutral during a shift skipped).
                    int n = 0, last = 0;
                    for (int i = i0; i <= i1; i++)
                    {
                        int g = s[i].Gear;
                        if (g <= 0) continue;
                        if (last > 0 && g < last) n++;
                        last = g;
                    }
                    return n;
                }
                case "rejected_shifts": return r.RejectedShifts;
                case "max_yaw_rate_dps": return Max(s, i0, i1, x => Math.Abs(x.YawRate)) * MathUtil.Rad2Deg;
                // ---------------- combination ----------------
                case "max_articulation_deg": return Max(s, i0, i1, x => Math.Abs(x.Articulation)) * MathUtil.Rad2Deg;
                case "final_articulation_deg": return Math.Abs(s[i1].Articulation) * MathUtil.Rad2Deg;
                case "kingpin_load_kn": return Mean(s, i0, i1, x => x.KingpinFz) / 1000;
                case "kingpin_load_vs_static": return r.StaticKingpinLoad > 0 ? Mean(s, i0, i1, x => x.KingpinFz) / r.StaticKingpinLoad : double.NaN;
                case "max_kingpin_long_kn": return Max(s, i0, i1, x => Math.Abs(x.KingpinFx)) / 1000;
                case "max_fifth_wheel_error_mm": return Max(s, i0, i1, x => x.FifthWheelError) * 1000;
                case "max_trailer_yaw_rate_dps": return Max(s, i0, i1, x => Math.Abs(x.TrailerYawRate)) * MathUtil.Rad2Deg;
                case "rearward_amplification":
                {
                    double tr = Max(s, i0, i1, x => Math.Abs(x.TrailerLatAccel));
                    double tk = Max(s, i0, i1, x => Math.Abs(x.LatAccel));
                    return tk > 1e-6 ? tr / tk : double.NaN;
                }
                case "articulation_settle_deg":
                    // Largest articulation in the window (use after the manoeuvre: residual oscillation).
                    return Max(s, i0, i1, x => Math.Abs(x.Articulation)) * MathUtil.Rad2Deg;
                case "lat_accel_at_first_lift":
                {
                    for (int i = i0; i <= i1; i++) if (s[i].WheelsOffGround > 0) return Math.Abs(s[i].LatAccel) / 9.81;
                    return double.NaN;
                }
                case "wheel_off_ground_time_s":
                {
                    // total time with any wheel (tractor or trailer) unloaded; samples are equally spaced
                    if (i1 <= i0) return 0;
                    double dtS = (s[i1].T - s[i0].T) / (i1 - i0), tOff = 0;
                    for (int i = i0; i <= i1; i++) if (s[i].WheelsOffGround > 0) tOff += dtS;
                    return tOff;
                }
                case "max_wheel_airtime_s":
                {
                    // longest continuous interval in which one single wheel is unloaded ("axle flight");
                    // arg 1 = tractor wheels only, otherwise every wheel of the combination
                    if (i1 <= i0) return 0;
                    double dtS = (s[i1].T - s[i0].T) / (i1 - i0), best = 0;
                    var run = new int[64];
                    for (int i = i0; i <= i1; i++)
                    {
                        ulong mask = s[i].OffMask;
                        int n = arg == 1 ? s[i].TractorWheelCount : 64;
                        for (int b = 0; b < n; b++)
                        {
                            run[b] = (mask & (1UL << b)) != 0 ? run[b] + 1 : 0;
                            best = Math.Max(best, run[b] * dtS);
                        }
                    }
                    return best;
                }
                case "wheel_lift": return Max(s, i0, i1, x => x.WheelsOffGround) > 0 ? 1 : 0;
                case "coupled_final": return s[i1].Coupled ? 1 : 0;
                case "coupling_events": return r.CouplingEvents;
                case "uncoupling_events": return r.UncouplingEvents;
                case "tractor_trailer_distance_m": return HorizDist(s[i1].Pos, s[i1].TrailerPos);
                case "landing_gear_load_kn": return Mean(s, i0, i1, x => x.LandingGearLoad) / 1000;
                // ---------------- air / brakes ----------------
                case "min_air_service_bar": return Min(s, i0, i1, x => Math.Min(x.AirFront, x.AirRear));
                case "min_air_trailer_bar": return Min(s, i0, i1, x => x.AirTrailer);
                case "min_air_park_bar": return Min(s, i0, i1, x => x.AirPark);
                case "final_air_service_bar": return Math.Min(s[i1].AirFront, s[i1].AirRear);
                case "low_air_warning": { for (int i = i0; i <= i1; i++) if (s[i].LowAirWarning) return 1; return 0; }
                case "time_low_air_warning":
                {
                    for (int i = i0; i <= i1; i++) if (s[i].LowAirWarning) return s[i].T;
                    return double.NaN;
                }
                case "time_low_air_warning_cleared":
                {
                    // Report the clearing that lasts through the end of the observation window.
                    if (s[i1].LowAirWarning) return double.NaN;
                    for (int i = i1; i >= Math.Max(1, i0); i--)
                        if (s[i - 1].LowAirWarning) return s[i].T;
                    return double.NaN;
                }
                case "stop_distance_in_window_m":
                {
                    // Measure the first complete, uninterrupted moving stop whose pedal onset is in this window.
                    for (int i = Math.Max(1, i0); i <= i1; i++)
                    {
                        if (s[i - 1].BrakeIn > 0.05 || s[i].BrakeIn <= 0.05 || Math.Abs(s[i - 1].SpeedFwd) < 0.05)
                            continue;
                        for (int j = i; j <= i1 && s[j].BrakeIn > 0.05; j++)
                            if (Math.Abs(s[j].SpeedFwd) < 0.05) return (s[j].Pos - s[i - 1].Pos).Magnitude;
                    }
                    return double.NaN;
                }
                case "trailer_emergency": { for (int i = i0; i <= i1; i++) if (s[i].TrailerEmergency) return 1; return 0; }
                case "brake_response_s":
                {
                    // Time from pedal application to 75 % of the final chamber pressure: arg 0 front, 1 rear, 2 trailer.
                    int ib = FirstBrake(s);
                    if (ib < 0) return double.NaN;
                    Func<Sample, double> p = arg < 0.5 ? (Func<Sample, double>)(x => x.ChamberFront) : arg < 1.5 ? x => x.ChamberRear : x => x.ChamberTrailer;
                    double final = 0;
                    for (int i = ib; i < Math.Min(s.Count, ib + (int)(2.0 / r.SampleDt)); i++) final = Math.Max(final, p(s[i]));
                    if (final <= 0.1) return double.NaN;
                    for (int i = ib; i < s.Count; i++) if (p(s[i]) >= 0.75 * final) return s[i].T - s[ib].T + r.SampleDt;
                    return double.NaN;
                }
                case "rear_lock_time_s":
                {
                    // Total time a tractor drive wheel is (nearly) locked: kinematic slip < -arg (default 0.5) while moving.
                    double thr = arg > 0 ? arg : 0.5, tot = 0;
                    for (int i = i0; i <= i1; i++) if (s[i].RearSlip < -thr) tot += r.SampleDt;
                    return tot;
                }
                case "trailer_lock_time_s":
                {
                    double thr = arg > 0 ? arg : 0.5, tot = 0;
                    for (int i = i0; i <= i1; i++) if (s[i].TrailerSlip < -thr) tot += r.SampleDt;
                    return tot;
                }
                case "max_retarder_torque_nm": return Max(s, i0, i1, x => x.RetarderTorque);
                case "max_engine_brake_torque_nm": return Max(s, i0, i1, x => x.EngineBrakeTorque);
                case "max_service_demand": return Max(s, i0, i1, x => x.BrakeDemand);
                case "max_clutch_temp_c": return Max(s, i0, i1, x => x.ClutchTemp);
                case "max_cab_pitch_deg": return Max(s, i0, i1, x => Math.Abs(x.CabPitch)) * MathUtil.Rad2Deg;
                case "max_cab_heave_mm": return Max(s, i0, i1, x => Math.Abs(x.CabHeave)) * 1000;
                case "parking_state_min": return Min(s, i0, i1, x => x.ParkingState);
                case "park_warning": { for (int i = i0; i <= i1; i++) if (s[i].ParkWarning) return 1; return 0; }
                // ---------------- shift interruption (ADR 0004 addendum 2026-11-10) ----------------
                case "max_shift_retard_torque_nm":
                {
                    // Wheel brakes (service + spring, all axles) + retarder + engine brake while an up-/down-shift
                    // is in progress: must be 0 unless the driver commands braking.
                    double m = 0;
                    for (int i = i0; i <= i1; i++)
                        if (s[i].AmtState >= (int)AmtState.ShiftTorqueRamp)
                            // The engine brake counts only while the clutch transmits: with the clutch open it only pulls the
                            // engine down to the new gear's speed (AMT up-shift sync, ADR 0134) and cannot brake the vehicle.
                            m = Math.Max(m, s[i].WheelBrakeTorque + s[i].RetarderTorque + (s[i].ClutchCmd > 0.01 ? s[i].EngineBrakeTorque : 0));
                    return m;
                }
                case "max_shift_eye_pitch_swing_deg":
                {
                    // ADR 0134 (owner feel test 2026-11-12, "buja jak sportowe auto"): peak-to-peak pitch of the driver's eye
                    // in the world (chassis pitch, nose up +, minus cab pitch relative to the frame, nose down +) within
                    // arg seconds (default 1.5) after the start of each shift; worst shift. The cab-view camera rides on
                    // the cab pivot, so this is the nod the player sees on every gear change.
                    double win = arg > 0 ? arg : 1.5, m = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++)
                    {
                        if (!(s[i].AmtState == (int)AmtState.ShiftTorqueRamp && s[i - 1].AmtState != (int)AmtState.ShiftTorqueRamp)) continue;
                        double lo = double.MaxValue, hi = double.MinValue;
                        for (int j = i; j <= i1 && s[j].T <= s[i].T + win; j++)
                        {
                            double e = s[j].Pitch - s[j].CabPitch;
                            lo = Math.Min(lo, e); hi = Math.Max(hi, e);
                        }
                        m = Math.Max(m, (hi - lo) * MathUtil.Rad2Deg);
                    }
                    return m;
                }
                case "min_accel_shift_gap_ms2":
                {
                    // Mean longitudinal acceleration (forward speed change / time) of each clutch-open gap (neutral +
                    // synchronisation), worst gap: only rolling resistance + aero (+ grade) may act. Per-gap mean, not
                    // the instantaneous value: the fifth-wheel surge when the driveline unloads swings the tractor
                    // a_long by +/-0.5-1 m/s2 for ~0.2 s with zero net impulse (real cab/trailer jolt, not braking).
                    double m = double.MaxValue; int g0 = -1;
                    for (int i = i0; i <= i1 + 1; i++)
                    {
                        bool gap = i <= i1 && (s[i].AmtState == (int)AmtState.ShiftNeutral || s[i].AmtState == (int)AmtState.ShiftSync);
                        if (gap) { if (g0 < 0) g0 = i; continue; }
                        if (g0 >= 0 && i - 1 > g0)
                            m = Math.Min(m, (s[i - 1].SpeedFwd - s[g0].SpeedFwd) / (s[i - 1].T - s[g0].T));
                        g0 = -1;
                    }
                    return m == double.MaxValue ? 0 : m;
                }
                // ---------------- soak ----------------
                case "max_kinetic_energy_j": return Max(s, i0, i1, x => x.KineticEnergy);
                case "nan_detected": return r.NanDetected ? 1 : 0;
                case "energy_total_j": return s[i1].KineticEnergy + s[i1].PotentialEnergy;
                case "energy_drift_j": return (s[i1].KineticEnergy + s[i1].PotentialEnergy) - (s[i0].KineticEnergy + s[i0].PotentialEnergy);
                case "max_energy_j": return Max(s, i0, i1, x => x.KineticEnergy + x.PotentialEnergy);
                // ---------------- free flight / chassis contact (ADR 0158) ----------------
                // Free flight = no wheel, landing-gear or collider contact in two consecutive samples: only gravity,
                // aero drag and internal (fifth-wheel) forces act, so E = KE + PE must not grow and the combined CoM
                // must follow ballistics (a = g, minus drag).
                case "free_flight_s":
                {
                    double tf = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) if (FreeFlight(s[i - 1]) && FreeFlight(s[i])) tf += s[i].T - s[i - 1].T;
                    return tf;
                }
                case "max_free_flight_energy_gain_j":
                {
                    double m = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++)
                        if (FreeFlight(s[i - 1]) && FreeFlight(s[i]))
                            m = Math.Max(m, (s[i].KineticEnergy + s[i].PotentialEnergy) - (s[i - 1].KineticEnergy + s[i - 1].PotentialEnergy));
                    return m;
                }
                case "max_free_flight_accel_error_ms2":
                {
                    // |a_com - g| over free-flight sample pairs (the remainder is aero drag, which is small at these speeds).
                    double m = 0;
                    var g = new Vec3(0, -9.81, 0);
                    for (int i = Math.Max(i0, 1); i <= i1; i++)
                        if (FreeFlight(s[i - 1]) && FreeFlight(s[i]))
                            m = Math.Max(m, ((s[i].SystemVel - s[i - 1].SystemVel) / (s[i].T - s[i - 1].T) - g).Magnitude);
                    return m;
                }
                case "max_body_penetration_m": return Max(s, i0, i1, x => x.BodyPenetration);
                case "min_com_height_m": return Min(s, i0, i1, x => x.ComHeightAboveGround); // above the ground below each CoM (grades, kerb boxes)
                case "body_contact_s":
                {
                    double tc = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) if (s[i].BodyContacts > 0) tc += s[i].T - s[i - 1].T;
                    return tc;
                }
                // ---------------- tractor-trailer body contact, heavy landing (ADR 0228) ----------------
                case "max_coupling_penetration_m": return Max(s, i0, i1, x => x.CouplingPenetration);
                case "max_coupling_contact_force_kn": return Max(s, i0, i1, x => x.CouplingContactForce) / 1000;
                case "coupling_contact_s":
                {
                    double tc = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) if (s[i].CouplingContacts > 0) tc += s[i].T - s[i - 1].T;
                    return tc;
                }
                case "max_articulation_rate_dps":
                {
                    // Relative yaw rate tractor vs trailer from the sampled articulation [deg/s].
                    double m = 0;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) m = Math.Max(m, Math.Abs(s[i].Articulation - s[i - 1].Articulation) / (s[i].T - s[i - 1].T));
                    return m * MathUtil.Rad2Deg;
                }
                case "max_body_rate_dps": return Max(s, i0, i1, x => Math.Max(x.TractorAngRate, x.TrailerAngRate)) * MathUtil.Rad2Deg;
                case "coupling_contact_restitution":
                {
                    // Yaw "restitution" of the first tractor-trailer contact: largest articulation rate AWAY from the contact
                    // within 1 s after the first contact sample, over the approach rate (largest |rate| towards it in the
                    // 0.5 s before). 0 = the trailer stays at the cab (plastic), 1 = elastic rebound. NaN without contact.
                    int ic = -1;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) if (s[i].CouplingContacts > 0) { ic = i; break; }
                    if (ic < 0) return double.NaN;
                    double sgn = Math.Sign(s[ic].Articulation);
                    double approach = 0, away = 0;
                    for (int i = Math.Max(1, ic - (int)Math.Round(0.5 / r.SampleDt)); i <= ic; i++)
                        approach = Math.Max(approach, sgn * (s[i].Articulation - s[i - 1].Articulation) / (s[i].T - s[i - 1].T));
                    int end = Math.Min(i1, ic + (int)Math.Round(1.0 / r.SampleDt));
                    for (int i = ic + 1; i <= end; i++)
                        away = Math.Max(away, -sgn * (s[i].Articulation - s[i - 1].Articulation) / (s[i].T - s[i - 1].T));
                    return approach > 1e-9 ? away / approach : 0;
                }
                case "drop_rebound_ratio":
                {
                    // Heavy landing (ADR 0228): share of the drop energy that comes back as the first rebound.
                    // PE of both bodies: drop E = PE(0) - PE(end, settled); rebound = highest PE after the deepest point of the
                    // first landing (within 1.5 s) minus PE(end). Plastic landing 0, elastic bounce 1.
                    int land = -1;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) if (!FreeFlight(s[i]) && FreeFlight(s[i - 1])) { land = i; break; }
                    if (land < 0) return double.NaN;
                    double peEnd = s[i1].PotentialEnergy, drop = s[i0].PotentialEnergy - peEnd;
                    if (drop <= 0) return double.NaN;
                    int win = (int)Math.Round(1.5 / r.SampleDt);
                    int bottom = land;
                    for (int i = land; i <= Math.Min(i1, land + win); i++) if (s[i].PotentialEnergy < s[bottom].PotentialEnergy) bottom = i;
                    double apex = s[bottom].PotentialEnergy;
                    for (int i = bottom; i <= Math.Min(i1, bottom + win); i++) apex = Math.Max(apex, s[i].PotentialEnergy);
                    return Math.Max(0, apex - peEnd) / drop;
                }
                case "drop_relaunch_s":
                {
                    // Time all wheels / colliders are off the ground again after the first landing [s].
                    int land = -1;
                    for (int i = Math.Max(i0, 1); i <= i1; i++) if (!FreeFlight(s[i]) && FreeFlight(s[i - 1])) { land = i; break; }
                    if (land < 0) return 0;
                    double tf = 0;
                    for (int i = land + 1; i <= i1; i++) if (FreeFlight(s[i - 1]) && FreeFlight(s[i])) tf += s[i].T - s[i - 1].T;
                    return tf;
                }
                case "max_tire_friction_ratio": return Max(s, i0, i1, x => x.MaxFrictionRatio);
                case "min_air_all_bar":
                    return Min(s, i0, i1, x => Math.Min(Math.Min(x.AirSupply, Math.Min(x.AirFront, x.AirRear)), Math.Min(x.AirPark, x.AirTrailer)));
                case "articulation_limit_excess_deg":
                    // How far the articulation angle ever went past the fifth-wheel yaw hard stop [deg] (must be 0).
                    return Math.Max(0, Max(s, i0, i1, x => Math.Abs(x.Articulation)) * MathUtil.Rad2Deg - r.ArticulationLimitDeg);
                case "max_cab_pitch_rate_dps": return MaxCabRate(s, i0, i1, r.SampleDt, x => x.CabPitch) * MathUtil.Rad2Deg;
                case "max_cab_roll_rate_dps": return MaxCabRate(s, i0, i1, r.SampleDt, x => x.CabRoll) * MathUtil.Rad2Deg;
                case "cab_spectrum_peak_hz":
                case "cab_spectrum_peak_amp_dps":
                {
                    // Naive DFT of the cab angular-velocity component (arg 0 = pitch rate, 1 = roll rate) over the
                    // window: dominant non-DC frequency [Hz] and its amplitude [deg/s] (2|X|/N).
                    Func<Sample, double> sig = arg < 0.5 ? (Func<Sample, double>)(x => x.CabPitch) : x => x.CabRoll;
                    int n = Math.Min(i1 - i0, 2048);
                    int a = i1 - n;
                    double dtS = r.SampleDt;
                    int m = n - 1;
                    double bestMag = 0; int bestK = 0;
                    for (int k = 1; k <= m / 2; k++)
                    {
                        double re = 0, im = 0;
                        for (int j = 0; j < m; j++)
                        {
                            double ph = -2 * Math.PI * k * j / m;
                            double rate = (sig(s[a + 1 + j]) - sig(s[a + j])) / dtS;
                            re += rate * Math.Cos(ph); im += rate * Math.Sin(ph);
                        }
                        double mag = Math.Sqrt(re * re + im * im) * 2 / m;
                        if (mag > bestMag) { bestMag = mag; bestK = k; }
                    }
                    if (name == "cab_spectrum_peak_hz") return bestK / (m * dtS);
                    return bestMag * MathUtil.Rad2Deg;
                }
                case "max_roll_rate_proxy_deg":
                    // Peak-to-peak body roll in the window (oscillation growth detector).
                    return (Max(s, i0, i1, x => x.Roll) - Min(s, i0, i1, x => x.Roll)) * MathUtil.Rad2Deg;
                default:
                    throw new ArgumentException($"Unknown metric '{name}'");
            }
        }

        /// <summary>Least-squares circle (Kasa) through the horizontal tractor-origin path, samples a..b.</summary>
        public static (double cx, double cz, double radius, double rms) FitCircle(List<Sample> s, int a, int b)
        {
            // Solve [x z 1] [p q c]^T = x^2 + z^2 (normal equations, centred for conditioning).
            double mx = 0, mz = 0; int n = 0;
            for (int i = a; i <= b; i++) { mx += s[i].Pos.x; mz += s[i].Pos.z; n++; }
            if (n < 3) return (double.NaN, double.NaN, double.NaN, double.NaN);
            mx /= n; mz /= n;
            double sxx = 0, sxz = 0, szz = 0, sxw = 0, szw = 0;
            for (int i = a; i <= b; i++)
            {
                double x = s[i].Pos.x - mx, z = s[i].Pos.z - mz, w = x * x + z * z;
                sxx += x * x; sxz += x * z; szz += z * z; sxw += x * w; szw += z * w;
            }
            double det = sxx * szz - sxz * sxz;
            if (Math.Abs(det) < 1e-12) return (double.NaN, double.NaN, double.NaN, double.NaN);
            double p = (sxw * szz - szw * sxz) / det, q = (szw * sxx - sxw * sxz) / det;
            double cx = mx + p / 2, cz = mz + q / 2, rs = 0;
            for (int i = a; i <= b; i++) rs += Math.Sqrt((s[i].Pos.x - cx) * (s[i].Pos.x - cx) + (s[i].Pos.z - cz) * (s[i].Pos.z - cz));
            double radius = rs / n, e2 = 0;
            for (int i = a; i <= b; i++)
            {
                double d = Math.Sqrt((s[i].Pos.x - cx) * (s[i].Pos.x - cx) + (s[i].Pos.z - cz) * (s[i].Pos.z - cz)) - radius;
                e2 += d * d;
            }
            return (cx, cz, radius, Math.Sqrt(e2 / n));
        }

        /// <summary>
        /// Swept annulus of the combination about the fitted centre: outer = farthest footprint corner, inner = nearest
        /// footprint point (exact point-to-rectangle distance, 0 if the centre lies under the body), over samples a..b.
        /// </summary>
        public static (double outer, double inner, double rms) Swept(RunResult r, int a, int b)
        {
            var s = r.Samples;
            var fit = FitCircle(s, a, b);
            if (double.IsNaN(fit.cx)) return (double.NaN, double.NaN, double.NaN);
            var e = r.Scenario.envelope;
            double outer = 0, inner = double.MaxValue;
            for (int i = a; i <= b; i++)
            {
                Rect(s[i].Pos, s[i].Fwd, e.tractorFrontZ, e.tractorRearZ, e.tractorHalfWidth, fit.cx, fit.cz, ref outer, ref inner);
                if (s[i].HasTrailer && s[i].Coupled)
                    Rect(s[i].TrailerPos, s[i].TrailerFwd, e.trailerFrontZ, e.trailerRearZ, e.trailerHalfWidth, fit.cx, fit.cz, ref outer, ref inner);
            }
            return (outer, inner, fit.rms);
        }

        static void Rect(Vec3 o, Vec3 fwd, double front, double rear, double hw, double cx, double cz, ref double outer, ref double inner)
        {
            double fx = fwd.x, fz = fwd.z, fl = Math.Sqrt(fx * fx + fz * fz);
            if (fl < 1e-9) return;
            fx /= fl; fz /= fl;
            // right of forward in the plan view (X east, Z north, Y up): (fz, -fx)
            double dx = cx - o.x, dz = cz - o.z;
            double lz = dx * fx + dz * fz, lx = dx * fz - dz * fx;
            double nz = lz - MathUtil.Clamp(lz, rear, front), nx = lx - MathUtil.Clamp(lx, -hw, hw);
            inner = Math.Min(inner, Math.Sqrt(nz * nz + nx * nx));
            double farZ = Math.Max(Math.Abs(front - lz), Math.Abs(lz - rear)), farX = Math.Abs(lx) + hw;
            outer = Math.Max(outer, Math.Sqrt(farZ * farZ + farX * farX));
        }

        static double MaxCabRate(List<Sample> s, int a, int b, double dtS, Func<Sample, double> f)
        {
            double m = 0;
            for (int i = Math.Max(a, 1); i <= b; i++) m = Math.Max(m, Math.Abs(f(s[i]) - f(s[i - 1])) / dtS);
            return m;
        }

        static bool FreeFlight(in Sample x) => x.WheelsTouching == 0 && x.BodyContacts == 0;

        static double Max(List<Sample> s, int a, int b, Func<Sample, double> f)
        {
            double m = double.MinValue;
            for (int i = a; i <= b; i++) m = Math.Max(m, f(s[i]));
            return m;
        }

        static double Min(List<Sample> s, int a, int b, Func<Sample, double> f)
        {
            double m = double.MaxValue;
            for (int i = a; i <= b; i++) m = Math.Min(m, f(s[i]));
            return m;
        }

        static double Mean(List<Sample> s, int a, int b, Func<Sample, double> f)
        {
            double sum = 0; int n = 0;
            for (int i = a; i <= b; i++) { sum += f(s[i]); n++; }
            return n > 0 ? sum / n : double.NaN;
        }

        static double HorizDist(Vec3 a, Vec3 b)
        {
            double dx = a.x - b.x, dz = a.z - b.z;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// Brake onset: the first rising edge of the brake pedal (released -> applied). A pedal already applied at the
        /// first sample (settle before a launch, ADR 0195 straight run) is not an onset; when the pedal is never released
        /// the first applied sample is used (unchanged for the brake_* scenarios, which all start released).
        /// </summary>
        static int FirstBrake(List<Sample> s)
        {
            int onset = FirstBrakeOnset(s, 1, s.Count - 1);
            if (onset >= 0) return onset;
            for (int i = 0; i < s.Count; i++) if (s[i].BrakeIn > 0.05) return i;
            return -1;
        }

        static int FirstBrakeOnset(List<Sample> s, int first, int last)
        {
            for (int i = Math.Max(first, 1); i <= last; i++)
                if (IsBrakeOnset(s, i)) return i;
            return -1;
        }

        static bool IsBrakeOnset(List<Sample> s, int i) => s[i].BrakeIn > 0.05 && s[i - 1].BrakeIn <= 0.05;

        static int IndexAt(RunResult r, double t)
        {
            var s = r.Samples;
            for (int i = 0; i < s.Count; i++) if (s[i].T >= t - 1e-9) return i;
            return s.Count - 1;
        }
    }
}
