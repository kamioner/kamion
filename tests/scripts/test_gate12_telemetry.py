import csv
import json

import numpy as np
import pytest

from scripts import gate12_telemetry


def write_drive(root, name, *, proxy, variation=0, fault=None):
    telemetry = root / 'synthetic' / name / 'telemetry'
    telemetry.mkdir(parents=True)
    if fault == 'no_csv':
        return

    dt = 0.01
    throttle_at = 100
    x = 0.0
    with (telemetry / 'drive-test.csv').open('w', newline='', encoding='utf-8') as stream:
        writer = csv.writer(stream)
        writer.writerow(['t', 'x', 'z', 'speed_kmh', 'throttle_in', 'brake_in', 'front_slip'])
        if proxy:
            end = 400 if fault == 'failed' else 1500
        else:
            end = 2900
        for i in range(end):
            elapsed = max(i - throttle_at, 0)
            if proxy:
                speed = min(40, 40 * elapsed / (200 + variation))
                braking = False
            else:
                ramp = 1482 + variation
                braking = elapsed >= ramp + 400
                speed = min(80, 80 * elapsed / ramp)
                if fault == 'no_time':
                    speed = min(speed, 79)
                if braking:
                    deceleration = 4 if fault == 'failed' else 6
                    speed = max(0, speed - (elapsed - ramp - 399) * dt * deceleration * 3.6)
            x += speed / 3.6 * dt
            writer.writerow([i * dt, x, 0, speed, int(i >= throttle_at), int(braking), 0])


@pytest.mark.parametrize(
    ('prefix', 'section', 'metric'),
    [
        ('c50_solo', '_repeatability_proxy', 't_0_target95_s'),
        ('s080_solo', '_repeatability_0_80', 't_0_80_s'),
    ],
)
@pytest.mark.parametrize(
    ('case', 'expected'),
    [
        ('two', 'INCOMPLETE'),
        ('valid', 'PASS'),
        ('spread', 'FAIL'),
        ('failed', 'INCOMPLETE'),
        ('no_csv', 'INCOMPLETE'),
        ('extra', 'INCOMPLETE'),
    ],
)
def test_repeatability_complete_set(tmp_path, prefix, section, metric, case, expected):
    proxy = prefix == 'c50_solo'
    for index in (1, 2):
        write_drive(tmp_path, f'{prefix}_{index}', proxy=proxy)
    if case == 'extra':
        write_drive(tmp_path, f'{prefix}_4', proxy=proxy)
    elif case != 'two':
        write_drive(tmp_path, f'{prefix}_3', proxy=proxy,
                    variation=(40 if proxy else 300) if case == 'spread' else 0,
                    fault=case if case in ('failed', 'no_csv') else None)

    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    device = summary['devices']['synthetic']
    result = device[section][metric]
    assert result['status'] == expected
    assert result['pass'] is (expected == 'PASS')
    if expected == 'INCOMPLETE':
        assert len(result['values']) == 2
        assert result['mean'] is None
        assert result['max_dev'] is None
        assert f'{prefix}_3' in result['excluded_runs']
    else:
        assert len(result['values']) == 3
        assert (result['max_dev'] <= 0.03) is (expected == 'PASS')
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert f'-> {expected}' in next(line for line in report.splitlines() if line.startswith(f'- {metric}:'))
    if case == 'failed':
        checks = device[f'{prefix}_3']['physics']['checks']
        expected_failure = 'steady_window' if proxy else 'mfdd_ms2'
        assert any(check['metric'] == expected_failure and not check['pass'] for check in checks)


def test_straight_missing_80_time_excludes_run(tmp_path):
    for index in (1, 2, 3):
        write_drive(tmp_path, f's080_solo_{index}', proxy=False,
                    fault='no_time' if index == 3 else None)

    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    device = summary['devices']['synthetic']
    assert device['s080_solo_3']['physics']['t_0_80_s'] is None
    assert device['_repeatability_0_80']['t_0_80_s']['status'] == 'INCOMPLETE'
    assert device['_repeatability_0_80']['t_0_60_s']['status'] == 'INCOMPLETE'


def circle_trace(coupled, error):
    t = np.arange(1200) / 100
    theta = t / 6
    trace = {
        't': t,
        'x': 10 * np.cos(theta),
        'z': 10 * np.sin(theta),
        'speed_kmh': np.full_like(t, 40),
        'articulation_deg': np.zeros_like(t),
    }
    if coupled is not None:
        trace['coupled'] = np.broadcast_to(coupled, t.shape).astype(float)
    if error is not None:
        trace['fifth_wheel_err_mm'] = np.full_like(t, error)
    return trace


def write_trace(root, run, trace):
    path = root / 'synthetic' / run / 'telemetry' / 'drive-test.csv'
    path.parent.mkdir(parents=True)
    with path.open('w', newline='', encoding='utf-8') as f:
        writer = csv.writer(f)
        writer.writerow(trace)
        writer.writerows(zip(*trace.values()))


@pytest.mark.parametrize(
    ('run', 'coupled', 'error', 'failed_metric'),
    [
        ('c50_40t', 0, 7, 'coupling_confirmed'),
        ('c50_40t', 1, 7, 'fifth_wheel_err_mm_max'),
        ('c50_40t', 1, 5, None),
        ('c50_solo_1', 0, 7, None),
        ('c50_solo_1', None, None, None),
        ('c50_empty', 0, 0, 'coupling_confirmed'),
        ('c50_empty', 1, 0, None),
        ('c50_40t', None, 0, 'coupling_confirmed'),
        ('c50_40t', 1, None, 'fifth_wheel_err_mm_max'),
        ('c50_40t', 1, np.nan, 'fifth_wheel_err_mm_max'),
    ],
)
def test_circle_report(tmp_path, run, coupled, error, failed_metric):
    write_trace(tmp_path, run, circle_trace(coupled, error))
    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    physics = summary['devices']['synthetic'][run]['physics']
    failed = [check['metric'] for check in physics['checks'] if not check['pass']]
    assert physics['pass'] is (failed_metric is None)
    assert failed == ([failed_metric] if failed_metric else [])
    if run.startswith('c50_solo'):
        assert all(check['metric'] != 'coupling_confirmed' for check in physics['checks'])
    if coupled == 1 and error in (5, 7):
        assert physics['fifth_wheel_err_mm_max'] == error
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert (f'FAIL {failed_metric}' if failed_metric else 'PASS') in report


@pytest.mark.parametrize(
    ('coupled', 'confirmed_samples'),
    [
        (np.arange(1200) < 1000, 0),
        (np.arange(1200) >= 1000, 200),
        (np.arange(1200) != 1000, 199),
        (np.where(np.arange(1200) == 1199, np.nan, 1), 199),
        (np.full(1200, 2), 0),
    ],
    ids=['before-window', 'throughout-window', 'drops-at-window-start', 'unknown', 'invalid-flag'],
)
def test_circle_coupling_uses_steady_window(coupled, confirmed_samples):
    physics = gate12_telemetry.analyse_run('c50_40t', circle_trace(coupled, 0), 40)
    check = next(check for check in physics['checks'] if check['metric'] == 'coupling_confirmed')
    assert check['value'] == confirmed_samples
    assert physics['pass'] is (confirmed_samples == 200)
