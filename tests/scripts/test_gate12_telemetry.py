import csv
import json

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
