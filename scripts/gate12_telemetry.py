"""Gates 1-2 phone analysis: reads the output of scripts/gate12-phone.ps1 (<out>/<serial>/<run>/telemetry/drive-*.csv
+ metrics.json) and writes <out>/gate12-summary.json and <out>/gate12-summary.md.

Checks (limits mirror the .NET runner scenarios, tests/physics/scenarios; WORKING_VALUE unless noted):
  park_*      drift of the tractor (x, z) from t0+5 s  <= 0.01 m (gate 1: "brak dryfu na postoju"), max speed <= 0.0036 km/h
              The entire time axis must be finite and nondecreasing before selecting the window.
              Every sample from t0+5 s must confirm both parking_in=1 and 0.05 < parking_state <= 1.
              Parking diagnostics use 1-based data rows, excluding the CSV header, and the original CSV time.
  c*_*        max |dv| per physics step <= 0.35 m/s (no teleport / solver explosion, docs/04 s6.11), no NaN,
              speed hold after reaching the target: std <= 1.5 km/h, mean within +/-1.5 km/h of the target
              The complete time axis must be finite and strictly increasing before any circle metrics.
              Both x and z must be finite throughout the steady window before fitting the path radius.
  c50_solo_N  repeatability of time 0->30 km/h and 0->38 km/h over the three runs: max deviation from the mean <= 3 %
              (circle50 is a PROXY for the straight 0->80 km/h gate)
  c50_empty, c50_40t
              coupled and finite articulation throughout the steady window, max |articulation| there,
              fifth wheel error max across the trace <= 5 mm (runner limit)
  s080_*      autopilot straight080 (ADR 0195): time 0->60 / 0->80 km/h from the throttle step, distance to 80, hold speed,
              stop distance 80->0 from the brake onset (first rising edge of brake_in), MFDD (UN R13 Annex 4, 0.8 v0..0.1 v0),
              max deceleration (0.1 s window), max |wheel slip| and wheel-lock time during the stop, lateral deviation in
              the stop; limits = the runner scenario tests/physics/scenarios/straight_0_80_0.json (same bands per preset)
              Run directory names are case-sensitive. Unsupported IDs are reported with the source CSV and have no band checks.
              Wheel-lock checks require a recognized recording configuration and finite samples for every recorded wheel
              while moving during the stop. Slip diagnostics use 1-based data rows, excluding the CSV header.
              Time must be finite and strictly increasing. Each locked moving sample counts the interval ending at it.
  s080_empty, s080_40t
              Require coupled=1 and finite fifth wheel and articulation measurements from the first throttle sample
              through the first stop sample, inclusive. Diagnostics also use 1-based data rows.
  s080_solo_N repeatability of time 0->60 / 0->80 km/h over the three runs: max deviation from the mean <= 3 % (gate 1)
              Both series require runs 1..3 with passing physics checks and finite, positive times for both metrics.
Frame metrics (p50/p95/p99, PSS, temperature) are copied from metrics.json; physics cost per step from step_us.
Every CSV header must have unique names. Duplicate diagnostics use 1-based column positions.
Every CSV sample must have the header's field count. Width diagnostics use 1-based data rows.
Repeatability compares numeric CSV values and preserves text fields, row order and column order.
Conflicting build labels block repeatability for the series without changing per-run physics results.
Driving runs require finite samples in all three velocity columns for the step check.
Velocity diagnostics identify the first bad sample per axis (1-based, excluding the CSV header).

Usage: uv run --project tools/perf python scripts/gate12_telemetry.py artifacts/gate12/<ts>
"""
import csv
import glob
import hashlib
import json
import math
import os
import sys

import numpy as np

DV_LIMIT = 0.35
VELOCITY_AXES = ('vel_x', 'vel_y', 'vel_z')
DRIFT_LIMIT = 0.01
# VehicleModel treats spring brakes as applied above this fraction of parking brake torque.
PARKING_STATE_APPLIED_THRESHOLD = 0.05
REPEAT_LIMIT = 0.03
REPEAT_RUN_COUNT = 3
SPEED_STD_LIMIT = 1.5
FW_ERR_LIMIT = 5.0
STRAIGHT_ARTICULATION_LIMIT = 2.0
CIRCLE_COMBINATION_RUNS = {'c50_empty', 'c50_40t'}
STRAIGHT_GATE_COMBINATION_RUNS = {'s080_empty', 's080_40t'}
TEXT_COLUMNS = {'config_id', 'commit'}


class DuplicateCsvHeaders(ValueError):
    def __init__(self, duplicates, samples):
        super().__init__('Duplicate CSV header fields')
        self.duplicates = duplicates
        self.samples = samples


class CsvRecordWidthError(ValueError):
    def __init__(self, sample, expected, actual, samples):
        super().__init__('Wrong CSV record width')
        self.sample = sample
        self.expected = expected
        self.actual = actual
        self.samples = samples


def decode_csv(rows):
    if not rows:
        return {}
    head = rows[0]
    positions = {}
    for column, field in enumerate(head, 1):
        positions.setdefault(field, []).append(column)
    duplicates = [{'field': field, 'columns': columns}
                  for field, columns in positions.items() if len(columns) > 1]
    if duplicates:
        raise DuplicateCsvHeaders(duplicates, len(rows) - 1)

    expected = len(head)
    for sample, row in enumerate(rows[1:], 1):
        if len(row) != expected:
            raise CsvRecordWidthError(sample, expected, len(row), len(rows) - 1)

    data = {}
    for i, h in enumerate(head):
        if h in ('config_id', 't'):
            data[h] = np.array([r[i] for r in rows[1:]], dtype=str)
            continue
        col = []
        for r in rows[1:]:
            try:
                col.append(float(r[i]))
            except ValueError:
                col.append(float('nan'))
        data[h] = np.array(col)
    return data


def canonical_numeric_cell(cell):
    try:
        value = float(cell)
    except ValueError:
        # Preserve unparseable cells so missing or malformed data cannot mask a difference.
        return cell
    return 0.0 if value == 0 else value


def trace_digest(rows):
    header = rows[0]
    numeric = [field not in TEXT_COLUMNS for field in header]
    records = [header]
    for row in rows[1:]:
        records.append([canonical_numeric_cell(cell) if is_numeric else cell
                        for cell, is_numeric in zip(row, numeric)])
    return hashlib.sha256(json.dumps(records).encode('utf-8')).digest()


def pct(a, q):
    a = a[np.isfinite(a)]
    return float(np.percentile(a, q)) if a.size else None


def fit_circle(x, z):
    a = np.c_[2 * x, 2 * z, np.ones_like(x)]
    b = x * x + z * z
    (cx, cz, c), *_ = np.linalg.lstsq(a, b, rcond=None)
    r = math.sqrt(max(c + cx * cx + cz * cz, 0.0))
    return cx, cz, r


def first_time(t, cond):
    idx = np.nonzero(cond)[0]
    return float(t[idx[0]]) if idx.size else None


def check_velocity_step(d, out):
    errors = []
    for axis in VELOCITY_AXES:
        if axis not in d:
            errors.append({'axis': axis, 'reason': 'missing_column'})
            continue
        bad = np.flatnonzero(~np.isfinite(d[axis]))
        if bad.size:
            index = int(bad[0])
            errors.append({'axis': axis, 'reason': 'non_finite',
                           'sample': index + 1, 'value': str(d[axis][index])})
    limit = f'<= {DV_LIMIT}'
    if errors:
        out['velocity_data_errors'] = errors
        return ('max_dv_step_ms', None, limit, False)

    velocity = np.column_stack([d[axis] for axis in VELOCITY_AXES])
    with np.errstate(over='ignore'):
        dv = np.hypot.reduce(np.diff(velocity, axis=0), axis=1)
    maximum = float(dv.max()) if dv.size else 0.0
    out['max_dv_step_ms'] = maximum if math.isfinite(maximum) else None
    return ('max_dv_step_ms', out['max_dv_step_ms'], limit, maximum <= DV_LIMIT)


def check_parking_brake(d, out, window):
    indices = np.flatnonzero(window)
    confirmed = np.ones(indices.size, dtype=bool)
    first_bad = None
    for field in ('parking_in', 'parking_state'):
        values = d[field][indices] if field in d else None
        if values is None:
            valid = np.zeros(indices.size, dtype=bool)
        elif field == 'parking_in':
            valid = values == 1
        else:
            valid = (values > PARKING_STATE_APPLIED_THRESHOLD) & (values <= 1)
        confirmed &= valid
        bad = np.flatnonzero(~valid)
        if not bad.size:
            continue
        sample = int(indices[bad[0]]) + 1
        if first_bad is not None and first_bad['sample'] <= sample:
            continue
        value = float(values[bad[0]]) if values is not None else None
        if value is None:
            reason = 'missing_column'
        elif not math.isfinite(value):
            reason = 'non_finite'
            value = str(value)
        elif not 0 <= value <= 1 or (field == 'parking_in' and value not in (0, 1)):
            reason = 'out_of_range'
        else:
            reason = 'not_applied'
        first_bad = {'sample': sample, 't_s': float(d['t'][sample - 1]),
                     'field': field, 'value': value, 'reason': reason}
    total = int(indices.size)
    count = int(confirmed.sum())
    out['parking_brake_coverage'] = {'confirmed_samples': count, 'window_samples': total,
                                     'first_bad_sample': first_bad}
    limit = f'all {total} evaluated samples' if total else 'nonempty evaluation window'
    return ('parking_brake_confirmed', count, limit, total > 0 and count == total)


def read_time_axis(d, *, strictly_increasing=False):
    if 't' not in d:
        return None, {'field': 't', 'reason': 'missing_column', 'sample': None,
                      'location': 'CSV header', 'value': None}

    cells = d['t']
    if strictly_increasing and not cells.size:
        return None, {'field': 't', 'reason': 'no_samples', 'sample': None,
                      'location': 'after CSV header', 'value': None}
    t = np.empty(cells.size)
    for index, cell in enumerate(cells):
        raw = str(cell).strip()
        try:
            stamp = float(cell)
        except ValueError:
            reason = 'invalid_number' if raw else 'empty_value'
        else:
            if not math.isfinite(stamp):
                reason = 'non_finite'
            elif index and stamp < t[index - 1]:
                reason = 'time_reversal'
            elif strictly_increasing and index and stamp == t[index - 1]:
                reason = 'duplicate_time'
            elif strictly_increasing and index and not math.isfinite(stamp - float(t[0])):
                reason = 'non_finite_span'
            else:
                t[index] = stamp
                continue
        return None, {'field': 't', 'reason': reason, 'sample': index + 1, 'value': raw}
    return t, None


def circle_position_errors(d, window):
    errors = []
    for field in ('x', 'z'):
        values = d.get(field)
        if values is None:
            errors.append({'field': field, 'reason': 'missing_column', 'sample': None,
                           'location': 'CSV header', 'value': None})
            continue
        bad = np.flatnonzero(window & ~np.isfinite(values))
        if bad.size:
            index = int(bad[0])
            errors.append({'field': field, 'reason': 'non_finite', 'sample': index + 1,
                           't_s': str(d['t'][index]), 'value': str(values[index])})
    return errors


def check_circle_articulation(d, out, window, steady_samples):
    field = 'articulation_deg'
    angles = d.get(field)
    confirmed = 0
    if angles is None:
        out['circle_articulation_error'] = {
            'field': field, 'reason': 'missing_column', 'location': 'CSV header',
        }
    else:
        finite = np.isfinite(angles[window])
        confirmed = int(np.count_nonzero(finite))
        if confirmed != steady_samples:
            index = np.flatnonzero(window)[np.flatnonzero(~finite)[0]]
            out['circle_articulation_error'] = {
                'field': field, 'reason': 'non_finite', 'sample': int(index) + 1,
                't_s': str(d['t'][index]),
            }
    return ('articulation_coverage', confirmed, f'== {steady_samples} finite steady samples',
            confirmed == steady_samples)


def analyse_run(name, d, target_kmh):
    parking = name.startswith('park')
    t, time_error = read_time_axis(d, strictly_increasing=not parking)
    if time_error:
        samples = len(next(iter(d.values()), ()))
        out = {'samples': samples, 'span_s': None, 'pass': False}
        if parking:
            out['parking_time_error'] = time_error
        else:
            out['circle_time_error'] = time_error
            out['checks'] = [{'metric': 'time_axis', 'value': None,
                              'limit': 'complete, finite and strictly increasing t', 'pass': False}]
        return out
    out = {'samples': int(t.size), 'span_s': float(t[-1] - t[0]) if t.size else 0.0}
    out['nan_detected'] = int(sum(int(np.isnan(d[k]).any()) for k in ('x', 'z', 'speed_kmh') if k in d))
    if 'step_us' in d:
        s = d['step_us']
        out['step_us'] = {'p50': pct(s, 50), 'p95': pct(s, 95), 'p99': pct(s, 99), 'max': float(np.nanmax(s))}
    checks = []
    if not parking or all(axis in d for axis in VELOCITY_AXES):
        checks.append(check_velocity_step(d, out))
    checks.append(('nan_detected', out['nan_detected'], '== 0', out['nan_detected'] == 0))
    if parking:
        m = t >= t[0] + 5 if t.size else np.zeros(0, dtype=bool)
        x, z = d['x'][m], d['z'][m]
        drift = float(np.max(np.hypot(x - x[0], z - z[0]))) if x.size else None
        vmax = float(np.nanmax(np.abs(d['speed_kmh'][m]))) if x.size else None
        states = d.get('parking_state')
        last_state = float(states[-1]) if states is not None and states.size else None
        if last_state is not None and not math.isfinite(last_state):
            last_state = None
        out.update(drift_m=drift, max_speed_kmh=vmax, parking_state_last=last_state)
        checks.append(('drift_m', drift, f'<= {DRIFT_LIMIT}', drift is not None and drift <= DRIFT_LIMIT))
        checks.append(('max_speed_kmh', vmax, '<= 0.0036', vmax is not None and vmax <= 0.0036))
        checks.append(check_parking_brake(d, out, m))
    else:
        sp = d['speed_kmh']
        t_move = first_time(t, sp > 0.5)
        t30 = first_time(t, sp >= 30) if target_kmh >= 30 else None
        tt = first_time(t, sp >= 0.95 * target_kmh)
        out.update(t_move_s=t_move, t_0_30_s=(t30 - t_move) if (t30 is not None and t_move is not None) else None,
                   t_0_target95_s=(tt - t_move) if (tt is not None and t_move is not None) else None, target_kmh=target_kmh)
        if tt is not None:
            m = t >= tt + 10
            if m.sum() > 100:
                out['speed_mean_kmh'] = float(np.nanmean(sp[m]))
                out['speed_std_kmh'] = float(np.nanstd(sp[m]))
                position_errors = circle_position_errors(d, m)
                checks.append(('position_coverage', 2 - len(position_errors),
                               '== 2 finite coordinate columns in steady window', not position_errors))
                if position_errors:
                    out['circle_position_errors'] = position_errors
                else:
                    x, z = d['x'][m], d['z'][m]
                    cx, cz, r = fit_circle(x, z)
                    rr = np.hypot(x - cx, z - cz)
                    out['path_radius_m'] = {'fit': r, 'std': float(np.std(rr)), 'min': float(rr.min()), 'max': float(rr.max())}
                checks.append(('speed_std_kmh', out['speed_std_kmh'], f'<= {SPEED_STD_LIMIT}', out['speed_std_kmh'] <= SPEED_STD_LIMIT))
                checks.append(('speed_mean_kmh', out['speed_mean_kmh'], f'{target_kmh} +/- 1.5', abs(out['speed_mean_kmh'] - target_kmh) <= 1.5))
                coupled = d.get('coupled')
                coupling_required = name in CIRCLE_COMBINATION_RUNS
                if coupling_required:
                    steady_samples = int(m.sum())
                    confirmed = int(np.count_nonzero(coupled[m] == 1)) if coupled is not None else 0
                    check_fifth_wheel = confirmed == steady_samples
                    checks.append(('coupling_confirmed', confirmed, f'== {steady_samples} steady samples (coupled=1)',
                                   check_fifth_wheel))
                    checks.append(check_circle_articulation(d, out, m, steady_samples))
                else:
                    check_fifth_wheel = 'articulation_deg' in d and coupled is not None and np.any(coupled > 0.5)
                if check_fifth_wheel:
                    if 'articulation_deg' in d and 'circle_articulation_error' not in out:
                        a = d['articulation_deg'][m]
                        a = a[np.isfinite(a)]
                        if a.size:
                            out['articulation_deg'] = {
                                'mean': float(np.mean(a)), 'std': float(np.std(a)), 'max_abs': float(np.max(np.abs(a))),
                            }
                    fw = d.get('fifth_wheel_err_mm')
                    fw_max = float(np.max(np.abs(fw))) if fw is not None and np.isfinite(fw).all() else None
                    out['fifth_wheel_err_mm_max'] = fw_max
                    checks.append(('fifth_wheel_err_mm_max', fw_max, f'<= {FW_ERR_LIMIT}', fw_max is not None and fw_max <= FW_ERR_LIMIT))
            else:
                checks.append(('steady_window', int(m.sum()), '> 100 samples', False))
        else:
            checks.append(('reached_target', 0, f'>= 0.95 x {target_kmh} km/h', False))
    out['checks'] = [{'metric': c[0], 'value': c[1], 'limit': c[2], 'pass': bool(c[3])} for c in checks]
    out['pass'] = all(c[3] for c in checks)
    return out


TARGETS = {'c50': 40.0, 'c25': 25.0}

# straight080 limits per preset: same bands as tests/physics/scenarios/straight_0_80_0.json (WORKING_VALUE / SOURCED there).
STRAIGHT_LIMITS = {
    'solo':  {'t60': (7, 20), 't80': (12, 32), 'stop': (32, 55)},
    'empty': {'t60': (12, 35), 't80': (20, 55), 'stop': (35, 61.2)},
    '40t':   {'t60': (25, 60), 't80': (40, 95), 'stop': (35, 61.2)},
    '24t':   {'t60': (12, 60), 't80': (20, 95), 'stop': (35, 61.2)},
}
# Phone run IDs from gate12-phone.ps1, plus the names used for offline imports.
STRAIGHT_RUN_PRESETS = {
    's080_solo_1': 'solo',
    's080_solo_2': 'solo',
    's080_solo_3': 'solo',
    's080_empty': 'empty',
    's080_40t': '40t',
    's080_solo': 'solo',
    's080_24t': '24t',
}
MFDD_LIMITS = (5.0, 8.0)
LAT_DEV_LIMIT = 0.5
LOCK_LIMIT_S = 0.05
SPEED_OVERSHOOT_KMH = 83.0
TRACTOR_SLIP_COLUMNS = tuple(f'{axle}_{side}_slip' for axle in ('front', 'rear') for side in ('L', 'R'))
TRAILER_SLIP_COLUMNS = tuple(f'T_{axle}_{side}_slip' for axle in ('axle1', 'axle2', 'axle3') for side in ('L', 'R'))


def straight_preset(name):
    return STRAIGHT_RUN_PRESETS.get(name)


def check_wheel_slip(d, out, preset, moving_rows, time_steps):
    configs = np.unique(d.get('config_id', []))
    config = str(configs[0]) if configs.size == 1 else None
    expected = None
    if config == 'tractor_4x2_generic':
        # DrivingLab connects the parked trailer model even for solo; the Unity recorder includes it.
        expected = TRACTOR_SLIP_COLUMNS + TRAILER_SLIP_COLUMNS
    elif config == 'straight_0_80_0':
        # The .NET runner writes the scenario ID and instantiates a trailer only for combinations.
        expected = TRACTOR_SLIP_COLUMNS if preset == 'solo' else TRACTOR_SLIP_COLUMNS + TRAILER_SLIP_COLUMNS

    errors = []
    available = [column for column in d if column.endswith('_slip')]
    if expected is None:
        errors.append({'channel': 'config_id', 'reason': (
            'missing_column' if 'config_id' not in d else 'unknown_configuration')})
    else:
        errors.extend({'channel': column, 'reason': 'missing_column'} for column in expected if column not in d)
        errors.extend({'channel': column, 'reason': 'unexpected_column'} for column in available if column not in expected)
    if not moving_rows.size:
        errors.append({'reason': 'no_moving_samples'})

    if available and moving_rows.size:
        slip = np.column_stack([d[column][moving_rows] for column in available])
        finite = np.isfinite(slip)
        for index, column in enumerate(available):
            bad = np.flatnonzero(~finite[:, index])
            if bad.size:
                first = bad[0]
                errors.append({'channel': column, 'reason': 'non_finite',
                               'sample': int(moving_rows[first]) + 1, 'value': str(slip[first, index])})
        if finite.any():
            magnitude_by_wheel = np.where(finite, np.abs(slip), -np.inf).max(axis=0)
            worst = int(magnitude_by_wheel.argmax())
            out['max_abs_slip'] = float(magnitude_by_wheel[worst])
            out['max_abs_slip_wheel'] = available[worst][:-5]
            locked_rows = moving_rows[np.any(finite & (slip < -0.5), axis=1)]
            observed = math.fsum(time_steps[locked_rows - 1])
            out['observed_wheel_lock_time_s' if errors else 'wheel_lock_time_s'] = observed
    if errors:
        out['wheel_slip_data_errors'] = errors
    out['wheel_slip_coverage'] = 'INCOMPLETE' if errors else 'COMPLETE'


def check_straight_combination(d, out, launch, stop):
    complete_window = launch is not None and stop is not None
    errors = [] if complete_window else [{'reason': 'missing_launch_to_stop_window'}]
    checks = []
    for channel, metric, maximum in (
        ('coupled', 'coupling_confirmed', None),
        ('fifth_wheel_err_mm', 'fifth_wheel_err_mm_max', FW_ERR_LIMIT),
        ('articulation_deg', 'max_abs_articulation_deg', STRAIGHT_ARTICULATION_LIMIT),
    ):
        limit = 'coupled=1 throughout launch to stop' if maximum is None else f'<= {maximum}'
        value = None
        passed = False
        if channel not in d:
            errors.append({'channel': channel, 'reason': 'missing_column'})
        elif complete_window:
            samples = d[channel][launch:stop + 1]
            finite = np.isfinite(samples)
            if maximum is None:
                valid = samples == 1
                value = int(np.count_nonzero(valid))
                limit = f'== {samples.size} launch-to-stop samples (coupled=1)'
            else:
                magnitude = np.abs(samples)
                valid = finite & (magnitude <= maximum)
                value = float(magnitude.max()) if finite.all() else None
                out[metric] = value
            bad = np.flatnonzero(~valid)
            passed = not bad.size
            if bad.size:
                first = bad[0]
                reason = 'not_coupled' if maximum is None else 'out_of_range'
                errors.append({'channel': channel, 'reason': reason if finite[first] else 'non_finite',
                               'sample': int(launch + first + 1), 'value': str(samples[first])})
        checks.append((metric, value, limit, passed))
    if errors:
        out['combination_data_errors'] = errors
    return checks


def analyse_straight(name, d):
    """Autopilot straight080 run (ADR 0195): same metric definitions as the .NET runner (Sim/Metrics.cs)."""
    preset = straight_preset(name)
    if preset is None:
        return {
            'preset': None,
            'error': f'Unsupported straight080 run ID {name!r}',
            'checks': [],
            'pass': False,
        }
    t, time_error = read_time_axis(d, strictly_increasing=True)
    if time_error:
        return {'preset': preset, 'samples': len(next(iter(d.values()), ())), 'span_s': None,
                'checks': [], 'pass': False, 'straight_time_error': time_error}
    n = t.size
    out = {'samples': int(n), 'span_s': float(t[-1] - t[0]), 'preset': preset}
    out['nan_detected'] = int(sum(int(np.isnan(d[k]).any()) for k in ('x', 'z', 'speed_kmh') if k in d))
    if 'step_us' in d:
        su = d['step_us']
        out['step_us'] = {'p50': pct(su, 50), 'p95': pct(su, 95), 'p99': pct(su, 99), 'max': float(np.nanmax(su))}
    lim = STRAIGHT_LIMITS[preset]
    checks = [check_velocity_step(d, out)]
    checks.append(('nan_detected', out['nan_detected'], '== 0', out['nan_detected'] == 0))
    time_steps = np.diff(t)
    dt = float(np.median(time_steps)) if n > 1 else 0.01
    v = np.abs(d['v_fwd']) if 'v_fwd' in d else d['speed_kmh'] / 3.6
    kmh = v * 3.6
    th, br = d['throttle_in'], d['brake_in']
    x, z = d['x'], d['z']
    ith = np.nonzero(th > 0.01)[0]
    require_combination = name in STRAIGHT_GATE_COMBINATION_RUNS
    if not ith.size or ith[0] == 0:
        checks.append(('launch_recorded', 0, 'throttle step inside the recording', False))
        if require_combination:
            checks.extend(check_straight_combination(d, out, None, None))
        out['checks'] = [{'metric': c[0], 'value': c[1], 'limit': c[2], 'pass': bool(c[3])} for c in checks]
        out['pass'] = False
        return out
    i0 = int(ith[0])
    t_th = float(t[i0]) - dt
    path = np.r_[0.0, np.cumsum(np.hypot(np.diff(x), np.diff(z)))]
    for key, kv in (('t_0_60_s', 60.0), ('t_0_80_s', 80.0)):
        idx = np.nonzero(kmh[i0:] >= kv)[0]
        out[key] = float(t[i0 + idx[0]] - t_th) if idx.size else None
    i80 = np.nonzero(kmh[i0:] >= 80.0)[0]
    out['s_0_80_m'] = float(path[i0 + i80[0]] - path[i0]) if i80.size else None
    out['max_speed_kmh'] = float(np.nanmax(kmh))
    # brake onset: first rising edge of the pedal after the throttle step
    rise = np.nonzero((br[1:] > 0.05) & (br[:-1] <= 0.05))[0] + 1
    rise = rise[rise > i0]
    ie = None
    if rise.size:
        ib = int(rise[0])
        if i80.size:
            hold = (np.arange(n) >= i0 + i80[0]) & (np.arange(n) < ib)
            if hold.sum() > 10:
                out['hold_mean_kmh'] = float(np.mean(kmh[hold])); out['hold_std_kmh'] = float(np.std(kmh[hold]))
        v0 = float(v[ib - 1])
        out['v_brake_kmh'] = v0 * 3.6
        ist = np.nonzero(v[ib:] < 0.05)[0]
        if ist.size:
            ie = ib + int(ist[0])
            out['stop_distance_m'] = float(np.hypot(x[ie] - x[ib - 1], z[ie] - z[ib - 1]))
            out['stop_time_s'] = float(t[ie] - t[ib - 1])
            seg = slice(ib, ie + 1)
            ia = np.nonzero(v[seg] <= 0.8 * v0)[0]; iz = np.nonzero(v[seg] <= 0.1 * v0)[0]
            if ia.size and iz.size and iz[0] > ia[0]:
                a, e = ib + ia[0], ib + iz[0]
                out['mfdd_ms2'] = float((v[a] ** 2 - v[e] ** 2) / (2 * (path[e] - path[a])))
            w = max(1, int(round(0.1 / dt)))
            if ie - ib > w:
                dec = (v[ib:ie + 1 - w] - v[ib + w:ie + 1]) / (w * dt)
                out['max_decel_ms2'] = float(np.max(dec))
            if 'a_long' in d:
                out['max_decel_a_long_ms2'] = float(-np.nanmin(d['a_long'][seg]))
            # lateral deviation in the stop, from the line through the onset point along the onset velocity
            hx, hz = x[ib] - x[ib - 1], z[ib] - z[ib - 1]
            hn = math.hypot(hx, hz) or 1.0
            lat = np.abs((x[seg] - x[ib - 1]) * (hz / hn) - (z[seg] - z[ib - 1]) * (hx / hn))
            out['stop_lat_dev_m'] = float(np.max(lat))
            check_wheel_slip(d, out, preset, ib + np.flatnonzero(v[seg] > 1.0), time_steps)
    # checks (runner bands)
    def band(metric, val, lo_hi):
        lo, hi = lo_hi
        checks.append((metric, val, f'{lo}..{hi}', val is not None and lo <= val <= hi))
    band('t_0_60_s', out.get('t_0_60_s'), lim['t60'])
    band('t_0_80_s', out.get('t_0_80_s'), lim['t80'])
    checks.append(('max_speed_kmh', out['max_speed_kmh'], f'<= {SPEED_OVERSHOOT_KMH}', out['max_speed_kmh'] <= SPEED_OVERSHOOT_KMH))
    band('stop_distance_m', out.get('stop_distance_m'), lim['stop'])
    band('mfdd_ms2', out.get('mfdd_ms2'), MFDD_LIMITS)
    sl = out.get('stop_lat_dev_m')
    checks.append(('stop_lat_dev_m', sl, f'<= {LAT_DEV_LIMIT}', sl is not None and sl <= LAT_DEV_LIMIT))
    lk = out.get('wheel_lock_time_s')
    # Subtracting timestamps can put an exact 50 ms interval slightly above the limit.
    lock_pass = lk is not None and (lk <= LOCK_LIMIT_S or math.isclose(lk, LOCK_LIMIT_S, rel_tol=0, abs_tol=1e-12))
    checks.append(('wheel_lock_time_s', lk, f'<= {LOCK_LIMIT_S}', lock_pass))
    if require_combination:
        checks.extend(check_straight_combination(d, out, i0, ie))
    elif 'fifth_wheel_err_mm' in d and 'coupled' in d and np.nanmax(d['coupled']) > 0.5:
        out['fifth_wheel_err_mm_max'] = float(np.nanmax(np.abs(d['fifth_wheel_err_mm'])))
        checks.append(('fifth_wheel_err_mm_max', out['fifth_wheel_err_mm_max'], f'<= {FW_ERR_LIMIT}', out['fifth_wheel_err_mm_max'] <= FW_ERR_LIMIT))
        if 'articulation_deg' in d:
            out['max_abs_articulation_deg'] = float(np.nanmax(np.abs(d['articulation_deg'][i0:])))
            checks.append(('max_abs_articulation_deg', out['max_abs_articulation_deg'], f'<= {STRAIGHT_ARTICULATION_LIMIT}', out['max_abs_articulation_deg'] <= STRAIGHT_ARTICULATION_LIMIT))
    out['checks'] = [{'metric': c[0], 'value': c[1], 'limit': c[2], 'pass': bool(c[3])} for c in checks]
    out['pass'] = all(c[3] for c in checks)
    return out


def known_build_label(label):
    # Both producers use BuildInfo.ShortLabel, including the version and optional -dirty suffix.
    return (isinstance(label, str) and bool(label.strip())
            and not label.endswith((' (editor)', ' (editor-dirty)', ' (unknown)', ' (unknown-dirty)')))


def check_build_identity(device, names):
    observations = []
    within_run_conflicts = []
    missing_runs = []
    for name in names:
        sources = device.get(name, {}).get('build_sources', [])
        observations.extend({'run': name, **source} for source in sources)
        if not sources:
            missing_runs.append(name)
        if len({source['label'] for source in sources}) > 1:
            within_run_conflicts.append(name)

    between_runs = (len({item['run'] for item in observations}) > 1
                    and len({item['label'] for item in observations}) > 1)
    if between_runs or within_run_conflicts:
        status = 'CONFLICT'
    else:
        status = 'UNVERIFIED' if missing_runs else 'VERIFIED'
    return {'status': status, 'observations': observations, 'missing_runs': missing_runs,
            'within_run_conflicts': within_run_conflicts, 'between_runs_conflict': between_runs}


def analyse_repeatability(device, prefix, metrics, trace_digests):
    qualified = []
    excluded = {}
    first_runs = {}
    names = [f'{prefix}{index}' for index in range(1, REPEAT_RUN_COUNT + 1)]
    build_identity = check_build_identity(device, names)
    for name in names:
        if name not in device:
            excluded[name] = 'missing run'
            continue
        physics = device[name].get('physics')
        if physics is None:
            excluded[name] = 'no telemetry'
            continue
        if not physics['pass']:
            failed = ', '.join(check['metric'] for check in physics['checks'] if not check['pass'])
            excluded[name] = f'physics FAIL ({failed})'
            continue
        missing_times = [key for key in metrics
                         if physics.get(key) is None or not math.isfinite(physics[key]) or physics[key] <= 0]
        if missing_times:
            excluded[name] = f'missing or invalid time ({", ".join(missing_times)})'
            continue
        digest = trace_digests[name]
        first = first_runs.setdefault(digest, name)
        if first != name:
            excluded[name] = (
                f"duplicate CSV records ({device[name]['telemetry_csv']}); "
                f"first occurrence: {first} ({device[first]['telemetry_csv']})"
            )
            continue
        qualified.append(physics)

    results = {}
    for key in metrics:
        values = [physics[key] for physics in qualified]
        mean = max_dev = None
        status = 'INCOMPLETE'
        if not excluded and build_identity['status'] != 'CONFLICT':
            mean = sum(values) / REPEAT_RUN_COUNT
            max_dev = max(abs(value - mean) for value in values) / mean
            status = 'PASS' if max_dev <= REPEAT_LIMIT else 'FAIL'
        results[key] = {'values': values, 'mean': mean, 'max_dev': max_dev,
                        'pass': status == 'PASS', 'status': status, 'excluded_runs': excluded,
                        'build_identity': build_identity}
    return results


def main(root):
    runs_file = os.path.join(root, 'gate12-runs.json')
    meta = json.load(open(runs_file, encoding='utf-8-sig')) if os.path.isfile(runs_file) else {}
    summary = {'root': root, 'apk': meta.get('apk'), 'devices': {}}
    for serial_dir in sorted(glob.glob(os.path.join(root, '*', ''))):
        serial = os.path.basename(os.path.dirname(serial_dir))
        dev = {}
        trace_digests = {}
        for run_dir in sorted(glob.glob(os.path.join(serial_dir, '*', ''))):
            name = os.path.basename(os.path.dirname(run_dir))
            r = {}
            repeat_run = name.startswith(('c50_solo_', 's080_solo_'))
            build_sources = []
            mp = os.path.join(run_dir, 'metrics.json')
            if os.path.isfile(mp):
                m = json.load(open(mp, encoding='utf-8-sig'))
                r['frame'] = m.get('frameTime'); r['gpuMs'] = m.get('gpuMs'); r['cpuMainMs'] = m.get('cpuMainMs')
                r['pssMb'] = m.get('pssMb'); r['batteryTempC'] = m.get('batteryTempC'); r['thermalStatus'] = m.get('thermalStatus')
                r['build'] = (m.get('gameSummary') or {}).get('build')
                if repeat_run and known_build_label(r['build']):
                    build_sources.append({'source': 'gameSummary.build', 'file': mp, 'label': r['build']})
            pattern = os.path.join(run_dir, 'telemetry', '**', 'drive-*.csv')
            csvs = sorted(path for path in glob.iglob(pattern, recursive=True) if os.path.isfile(path))
            if len(csvs) > 1:
                r['telemetry_candidates'] = csvs
                r['physics'] = {
                    'pass': False,
                    'checks': [{'metric': 'ambiguous_telemetry', 'value': len(csvs), 'limit': 'one CSV', 'pass': False}],
                }
            elif csvs:
                straight = name.lower().startswith('s080')
                r['telemetry_csv'] = csvs[0]
                try:
                    with open(r['telemetry_csv'], newline='', encoding='utf-8') as f:
                        reader = csv.reader(f, strict=True)
                        rows = list(reader)
                    d = decode_csv(rows)
                except csv.Error as error:
                    r['physics'] = {
                        'pass': False,
                        'csv_syntax_error': {
                            'file': r['telemetry_csv'], 'line': reader.line_num, 'reason': str(error),
                        },
                        'checks': [{'metric': 'csv_syntax', 'value': None, 'limit': 'valid CSV', 'pass': False}],
                    }
                except DuplicateCsvHeaders as error:
                    r['physics'] = {
                        'samples': error.samples, 'pass': False, 'header_errors': error.duplicates,
                        'checks': [{'metric': 'csv_header', 'value': None, 'limit': 'unique field names', 'pass': False}],
                    }
                except CsvRecordWidthError as error:
                    r['physics'] = {
                        'samples': error.samples, 'pass': False,
                        'csv_width_error': {
                            'file': r['telemetry_csv'], 'sample': error.sample,
                            'expected_fields': error.expected, 'actual_fields': error.actual,
                        },
                        'checks': [{'metric': 'csv_width', 'value': error.actual, 'limit': error.expected, 'pass': False}],
                    }
                else:
                    r['physics'] = (analyse_straight(name, d) if straight
                                    else analyse_run(name, d, TARGETS.get(name.split('_')[0], 40.0)))
                    for error in r['physics'].get('circle_position_errors', []):
                        error['file'] = r['telemetry_csv']
                        if error['sample'] is not None:
                            column = rows[0].index(error['field'])
                            error['value'] = rows[error['sample']][column]
                    if repeat_run:
                        if 'commit' in d:
                            col = rows[0].index('commit')
                            for label in dict.fromkeys(row[col] for row in rows[1:]):
                                if known_build_label(label):
                                    build_sources.append({'source': 'commit', 'file': r['telemetry_csv'], 'label': label})
                        if r['physics']['pass']:
                            trace_digests[name] = trace_digest(rows)
                coverage = r['physics'].get('parking_brake_coverage')
                if coverage and coverage['first_bad_sample']:
                    coverage['first_bad_sample']['file'] = r['telemetry_csv']
                if time_error := (r['physics'].get('straight_time_error') or r['physics'].get('parking_time_error')
                                  or r['physics'].get('circle_time_error')):
                    time_error['file'] = r['telemetry_csv']
                if articulation_error := r['physics'].get('circle_articulation_error'):
                    articulation_error['file'] = r['telemetry_csv']
            if build_sources:
                r['build_sources'] = build_sources
            dev[name] = r
        if any(name.startswith('c50_solo_') for name in dev):
            dev['_repeatability_proxy'] = analyse_repeatability(
                dev, 'c50_solo_', ('t_0_30_s', 't_0_target95_s'), trace_digests)
        if any(name.startswith('s080_solo_') for name in dev):
            dev['_repeatability_0_80'] = analyse_repeatability(
                dev, 's080_solo_', ('t_0_60_s', 't_0_80_s'), trace_digests)
        summary['devices'][serial] = dev
    with open(os.path.join(root, 'gate12-summary.json'), 'w', encoding='utf-8') as f:
        json.dump(summary, f, indent=2)
    lines = [f'# Gate 1-2 phone summary ({root})', '', f"APK: {summary['apk']}", '']
    for serial, dev in summary['devices'].items():
        lines += [f'## {serial}', '', '| run | build | FPS mean | p50/p95/p99 ms | PSS MB | temp C | step_us p50/p99 | physics | notes |', '|---|---|---|---|---|---|---|---|---|']
        for name, r in dev.items():
            if name.startswith('_'):
                continue
            fr = r.get('frame') or {}
            ph = r.get('physics') or {}
            su = ph.get('step_us') or {}
            fails = [c['metric'] for c in ph.get('checks', []) if not c['pass']]
            note = ', '.join(f"{k}={ph[k]:.4g}" for k in ('drift_m', 't_0_30_s', 't_0_target95_s', 'speed_std_kmh', 't_0_60_s', 't_0_80_s', 's_0_80_m',
                                                           'stop_distance_m', 'mfdd_ms2', 'max_decel_ms2', 'max_abs_slip', 'wheel_lock_time_s',
                                                           'observed_wheel_lock_time_s',
                                                           'stop_lat_dev_m', 'max_dv_step_ms', 'fifth_wheel_err_mm_max',
                                                           'max_abs_articulation_deg') if isinstance(ph.get(k), (int, float)))
            if candidates := r.get('telemetry_candidates'):
                note = f"Ambiguous telemetry ({len(candidates)} CSV files): {', '.join(candidates)}"
                note = note.replace('|', r'\|')
            if ph.get('error'):
                note = f"{ph['error']} ({r['telemetry_csv']})"
            if header_errors := ph.get('header_errors'):
                details = []
                for error in header_errors:
                    columns = ', '.join(map(str, error['columns']))
                    details.append(f"{error['field']!r} (columns {columns})")
                note = f"Duplicate CSV header fields: {', '.join(details)}, {r['telemetry_csv']}"
                note = note.replace('|', r'\|')
            if width_error := ph.get('csv_width_error'):
                note = (f"Wrong CSV record width, sample {width_error['sample']}: "
                        f"expected {width_error['expected_fields']} fields, read {width_error['actual_fields']}, "
                        f"{width_error['file']}").replace('|', r'\|')
            if syntax_error := ph.get('csv_syntax_error'):
                note = (f"CSV syntax error at line {syntax_error['line']}: {syntax_error['reason']}, "
                        f"{syntax_error['file']}").replace('|', r'\|')
            if time_error := (ph.get('straight_time_error') or ph.get('parking_time_error')
                              or ph.get('circle_time_error')):
                reason = time_error['reason'].replace('_', ' ')
                location = time_error.get('location') or f"sample {time_error['sample']}"
                note = f"{time_error['field']} ({reason}), {location}, {time_error['file']}".replace('|', r'\|')
            for error in ph.get('circle_position_errors', []):
                detail = (f"{error['field']} (missing column), {error['location']}"
                          if error['sample'] is None else
                          f"{error['field']} = {error['value']!r} (non finite), "
                          f"sample {error['sample']}, t={error['t_s']} s")
                note = ', '.join(filter(None, (note, f"{detail}, {error['file']}".replace('|', r'\|'))))
            if articulation_error := ph.get('circle_articulation_error'):
                reason = articulation_error['reason'].replace('_', ' ')
                location = articulation_error.get('location')
                if location is None:
                    location = f"sample {articulation_error['sample']}, t={articulation_error['t_s']} s"
                detail = f"{articulation_error['field']} ({reason}), {location}, {articulation_error['file']}"
                note = ', '.join(filter(None, (note, detail.replace('|', r'\|'))))
            if coverage := ph.get('parking_brake_coverage'):
                details = [f"parking brake {coverage['confirmed_samples']}/{coverage['window_samples']} confirmed"]
                if bad := coverage['first_bad_sample']:
                    reason = bad['reason'].replace('_', ' ')
                    value = '' if bad['value'] is None else f" = {bad['value']}"
                    details.append(f"{bad['field']}{value} ({reason}), sample {bad['sample']}, "
                                   f"t={bad['t_s']} s, {bad['file']}")
                note = ', '.join(filter(None, (note, *details)))
            for error in ph.get('velocity_data_errors', []):
                axis = error['axis']
                detail = (f"sample {error['sample']}: {error['value']} (non-finite)"
                          if error['reason'] == 'non_finite' else 'missing column')
                note = ', '.join(filter(None, (note, f'{axis}: {detail}')))
            if ph.get('wheel_slip_coverage') == 'INCOMPLETE':
                details = ['wheel slip coverage INCOMPLETE']
                for error in ph['wheel_slip_data_errors']:
                    channel = error.get('channel')
                    detail = (f"sample {error['sample']}: {error['value']} (non-finite)"
                              if error['reason'] == 'non_finite' else error['reason'].replace('_', ' '))
                    details.append(f'{channel}: {detail}' if channel else detail)
                note = ', '.join(filter(None, (note, *details)))
            for error in ph.get('combination_data_errors', []):
                channel = error.get('channel')
                reason = error['reason'].replace('_', ' ')
                detail = (f"sample {error['sample']}: {error['value']} ({reason})"
                          if 'sample' in error else reason)
                note = ', '.join(filter(None, (note, f'{channel}: {detail}' if channel else detail)))
            status = 'PASS' if ph.get('pass') else 'FAIL' if ph else 'no telemetry'
            if fails:
                status += ' ' + ','.join(fails)
            lines.append(f"| {name} | {r.get('build')} | {fr.get('meanFps')} | {fr.get('p50Ms')}/{fr.get('p95Ms')}/{fr.get('p99Ms')} | {r.get('pssMb')} | {r.get('batteryTempC')} | "
                         f"{su.get('p50')}/{su.get('p99')} | {status} | {note} |")
        for section, heading in (
            ('_repeatability_proxy', 'Repeatability PROXY (circle50; gate asks straight 0-80 x3)'),
            ('_repeatability_0_80', 'Repeatability 0-60 / 0-80 km/h (straight080, solo)'),
        ):
            if section not in dev:
                continue
            lines += ['', heading + f' ({REPEAT_RUN_COUNT} runs; limit {REPEAT_LIMIT:.0%})', '']
            results = dev[section]
            identity = next(iter(results.values()))['build_identity']
            lines.append(f"- Build identity: {identity['status']}")
            if identity['between_runs_conflict']:
                lines.append('  - Conflicting build labels across runs')
            if identity['within_run_conflicts']:
                lines.append(f"  - Conflicting build labels within: {', '.join(identity['within_run_conflicts'])}")
            if identity['missing_runs']:
                lines.append(f"  - No known build label: {', '.join(identity['missing_runs'])}")
            for item in identity['observations']:
                lines.append(f"  - {item['run']}: {item['source']} = {item['label']!r} ({item['file']})")
            for key, result in results.items():
                values = ', '.join(f'{value:.2f}' for value in result['values']) or 'none'
                if result['status'] == 'INCOMPLETE':
                    excluded = ', '.join(f'{name}: {reason}' for name, reason in result['excluded_runs'].items())
                    detail = f"{len(result['values'])}/{REPEAT_RUN_COUNT} valid runs"
                    if excluded:
                        detail += f' ({excluded})'
                    if identity['status'] == 'CONFLICT':
                        detail += ' for physics and trace checks; conflicting build labels'
                else:
                    detail = f"mean {result['mean']:.2f} s, max dev {result['max_dev']:.2%}"
                lines.append(f"- {key}: [{values}] {detail} -> {result['status']}")
        lines.append('')
    with open(os.path.join(root, 'gate12-summary.md'), 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines))
    print('\n'.join(lines))


if __name__ == '__main__':
    if len(sys.argv) != 2:
        print(__doc__)
        sys.exit(2)
    main(sys.argv[1])
