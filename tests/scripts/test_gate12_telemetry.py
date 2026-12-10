import csv
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
import pytest

from scripts import gate12_telemetry


TRACTOR_SLIPS = ('front_L_slip', 'front_R_slip', 'rear_L_slip', 'rear_R_slip')
TRAILER_SLIPS = ('T_axle1_L_slip', 'T_axle1_R_slip', 'T_axle2_L_slip', 'T_axle2_R_slip',
                 'T_axle3_L_slip', 'T_axle3_R_slip')


def write_drive(root, name, *, proxy, variation=0, fault=None, velocity_fault=None,
                slip_fault=None, config_id='straight_0_80_0', step_us=10):
    telemetry = root / 'synthetic' / name / 'telemetry'
    telemetry.mkdir(parents=True, exist_ok=True)
    if fault == 'no_csv':
        return

    dt = 0.01
    throttle_at = 100
    distance = 0.0
    velocity_fault = velocity_fault or {}
    axes = ('vel_x', 'vel_y', 'vel_z')
    columns = [axis for axis in axes if velocity_fault.get(axis, '') is not None]
    slip_columns = list(TRACTOR_SLIPS + (TRAILER_SLIPS if config_id == 'tractor_4x2_generic' else ()))
    if slip_fault == 'missing':
        slip_columns.remove('front_L_slip')
    if slip_fault == 'missing_trailer':
        slip_columns.remove('T_axle3_R_slip')
    config_columns = ['config_id'] if config_id is not None else []
    with (telemetry / 'drive-test.csv').open('w', newline='', encoding='utf-8') as stream:
        writer = csv.writer(stream)
        writer.writerow(['t', 'x', 'z', 'speed_kmh', 'throttle_in', 'brake_in', 'step_us',
                         *slip_columns, *columns, *config_columns])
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
            speed_ms = speed / 3.6
            distance += speed_ms * dt
            x, z = distance, 0
            velocity = dict(zip(axes, (speed_ms, 0, 0)))
            if proxy:
                angle = distance / 50
                x, z = 50 * np.sin(angle), 50 * np.cos(angle)
                velocity.update(vel_x=speed_ms * np.cos(angle), vel_z=-speed_ms * np.sin(angle))
            if i == 1000:
                velocity.update(velocity_fault)
            slip = dict.fromkeys(slip_columns, 0)
            if 2000 <= i < 2008 and slip_fault in ('lock', 'NaN', 'inf', '-inf'):
                slip['front_L_slip'] = -0.75 if slip_fault == 'lock' else slip_fault
            if slip_fault == 'all_invalid':
                slip = dict.fromkeys(slip_columns, 'NaN')
            if slip_fault == 'outside_window' and i in (0, 1000, 2899):
                slip['front_L_slip'] = 'NaN'
            config = ['' if slip_fault == 'missing_config_sample' and i == 2000 else config_id] if config_columns else []
            writer.writerow([i * dt, x, z, speed, int(i >= throttle_at), int(braking), step_us,
                             *(slip[channel] for channel in slip_columns),
                             *(velocity[axis] for axis in columns), *config])


def read_synthetic_device(root):
    completed = subprocess.run(
        [sys.executable, '-B', gate12_telemetry.__file__, str(root)],
        capture_output=True, check=False,
    )
    assert completed.returncode == 0, completed.stderr
    assert not completed.stderr
    report = (root / 'gate12-summary.json').read_text(encoding='utf-8')
    return json.loads(report, parse_constant=lambda value: pytest.fail(value))['devices']['synthetic']


@pytest.mark.parametrize(('irregular', 'lock_rows', 'expected_lock', 'passed'), [
    (False, 8, 0.080, False),
    (True, 8, 0.085, False),
    (False, 0, 0.000, True),
    (True, 0, 0.000, True),
    (False, 5, 0.050, True),
])
def test_straight_lock_time_uses_sample_intervals(tmp_path, irregular, lock_rows, expected_lock, passed):
    for index in range(1, 4):
        write_drive(tmp_path, f's080_solo_{index}', proxy=False, step_us=10 + index)
    trace = tmp_path / 'synthetic/s080_solo_3/telemetry/drive-test.csv'
    with trace.open(newline='', encoding='utf-8') as stream:
        header, *rows = csv.reader(stream)
    front_left = header.index('front_L_slip')
    front_right = header.index('front_R_slip')
    for index, row in enumerate(rows):
        stamp_ms = index * 10 - (index % 3) * 5 if irregular else index * 10
        row[0] = f'{stamp_ms / 1000:.3f}'
        if 2000 <= index < 2000 + lock_rows:
            row[front_left] = row[front_right] = '-0.75'
    with trace.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream).writerows([header, *rows])

    series = read_synthetic_device(tmp_path)
    physics = series['s080_solo_3']['physics']
    assert physics['pass'] is passed
    assert physics['wheel_lock_time_s'] == pytest.approx(expected_lock)
    assert physics['max_abs_slip'] == (0.75 if lock_rows else 0)
    assert physics['wheel_slip_coverage'] == 'COMPLETE'
    assert physics['stop_distance_m'] == series['s080_solo_1']['physics']['stop_distance_m']
    for repeat in series['_repeatability_0_80'].values():
        assert repeat['status'] == ('PASS' if passed else 'INCOMPLETE')
        assert len(repeat['values']) == (3 if passed else 2)


@pytest.mark.parametrize(('stamp', 'reason', 'location'), [
    ('', 'empty_value', 'sample 2001'),
    ('broken', 'invalid_number', 'sample 2001'),
    ('NaN', 'non_finite', 'sample 2001'),
    ('inf', 'non_finite', 'sample 2001'),
    ('19.99', 'duplicate_time', 'sample 2001'),
    ('19.98', 'time_reversal', 'sample 2001'),
    (None, 'missing_column', 'CSV header'),
    (None, 'no_samples', 'after CSV header'),
])
def test_invalid_straight_time_excludes_only_bad_run(tmp_path, stamp, reason, location):
    for index in range(1, 4):
        write_drive(tmp_path, f's080_solo_{index}', proxy=False, step_us=10 + index)
    trace = tmp_path / 'synthetic/s080_solo_3/telemetry/drive-test.csv'
    with trace.open(newline='', encoding='utf-8') as stream:
        header, *rows = csv.reader(stream)
    if reason == 'missing_column':
        header = header[1:]
        rows = [row[1:] for row in rows]
    elif reason == 'no_samples':
        rows = []
    else:
        if reason == 'duplicate_time':
            stamp = rows[1999][0]
        rows[2000][0] = stamp
    with trace.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream).writerows([header, *rows])

    series = read_synthetic_device(tmp_path)
    assert all(series[f's080_solo_{index}']['physics']['pass'] for index in (1, 2))
    bad_run = series['s080_solo_3']
    physics = bad_run['physics']
    assert not physics['pass']
    assert 'wheel_lock_time_s' not in physics
    assert physics['samples'] == len(rows)
    sample = 2001 if stamp is not None else None
    expected = {'field': 't', 'reason': reason, 'sample': sample, 'value': stamp,
                'file': bad_run['telemetry_csv']}
    if sample is None:
        expected['location'] = location
    assert physics['straight_time_error'] == expected
    for repeat in series['_repeatability_0_80'].values():
        assert repeat['status'] == 'INCOMPLETE'
        assert len(repeat['values']) == 2
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert f"| FAIL | t ({reason.replace('_', ' ')}), {location}, {bad_run['telemetry_csv']} |" in report


@pytest.mark.parametrize(('case', 'stamp', 'reason'), [
    ('control', '14.00', None),
    ('reversal', '13.95', 'time_reversal'),
    ('duplicate', '13.99', 'duplicate_time'),
    ('nan', 'NaN', 'non_finite'),
    ('empty_cell', '', 'empty_value'),
    ('missing_column', None, 'missing_column'),
    ('header_only', None, 'no_samples'),
    ('empty_file', None, 'missing_column'),
])
def test_invalid_circle_time_excludes_only_bad_run(tmp_path, case, stamp, reason):
    for index in range(1, 4):
        write_drive(tmp_path, f'c50_solo_{index}', proxy=True, variation=index - 2)
    name = 'c50_solo_3'
    path = tmp_path / 'synthetic' / name / 'telemetry' / 'drive-test.csv'
    with path.open(newline='', encoding='utf-8') as stream:
        header, *rows = csv.reader(stream)
    sample = 1401 if stamp is not None else None
    location = None
    if sample is not None:
        rows[sample - 1][0] = stamp
    elif case == 'missing_column':
        header = header[1:]
        rows = [row[1:] for row in rows]
        location = 'CSV header'
    elif case == 'header_only':
        rows = []
        location = 'after CSV header'
    else:
        rows = []
        location = 'CSV header'
    with path.open('w', newline='', encoding='utf-8') as stream:
        if case != 'empty_file':
            csv.writer(stream).writerows([header, *rows])

    series = read_synthetic_device(tmp_path)
    assert all(series[f'c50_solo_{index}']['physics']['pass'] for index in (1, 2))
    run = series[name]
    physics = run['physics']
    assert physics['pass'] is (reason is None)
    assert physics['samples'] == len(rows)
    for metric, repeat in series['_repeatability_proxy'].items():
        good_values = [series[f'c50_solo_{index}']['physics'][metric] for index in (1, 2)]
        if reason is None:
            assert repeat['status'] == 'PASS'
            assert repeat['values'] == good_values + [physics[metric]]
        else:
            assert metric not in physics
            assert repeat['status'] == 'INCOMPLETE'
            assert repeat['values'] == good_values
            assert repeat['excluded_runs'] == {name: 'physics FAIL (time_axis)'}
    if reason is None:
        return
    assert 'speed_mean_kmh' not in physics
    expected = {'field': 't', 'reason': reason, 'sample': sample, 'value': stamp,
                'file': run['telemetry_csv']}
    if location:
        expected['location'] = location
    assert physics['circle_time_error'] == expected
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    run_line = next(line for line in report.splitlines() if line.startswith(f'| {name} |'))
    detail = f"t ({reason.replace('_', ' ')}), {location or 'sample 1401'}, {run['telemetry_csv']}"
    assert f'| FAIL time_axis | {detail} |' in run_line
    assert report.count('2/3 valid runs') == 2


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
        write_drive(tmp_path, f'{prefix}_{index}', proxy=proxy, step_us=10 + index)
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
                    fault='no_time' if index == 3 else None, step_us=10 + index)

    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    device = summary['devices']['synthetic']
    assert device['s080_solo_3']['physics']['t_0_80_s'] is None
    assert device['_repeatability_0_80']['t_0_80_s']['status'] == 'INCOMPLETE'
    assert device['_repeatability_0_80']['t_0_60_s']['status'] == 'INCOMPLETE'


def write_build_series(root, prefix, last_labels, common):
    for index in range(1, 4):
        name = f'{prefix}_{index}'
        write_drive(root, name, proxy=prefix == 'c50_solo', step_us=10 + index)
        metrics, commit = last_labels if index == 3 else (common, common)
        run = root / 'synthetic' / name
        if metrics is not None:
            (run / 'metrics.json').write_text(json.dumps({'gameSummary': {'build': metrics}}), encoding='utf-8')
        if commit is not None:
            path = run / 'telemetry/drive-test.csv'
            with path.open(newline='', encoding='utf-8') as stream:
                header, *rows = csv.reader(stream)
            with path.open('w', newline='', encoding='utf-8') as stream:
                writer = csv.writer(stream)
                writer.writerow([*header, 'commit'])
                writer.writerows([*row, commit] for row in rows)


BUILD_A = '0.1.0 (123456789a)'
BUILD_B = '0.1.0 (abcdef1234)'


@pytest.mark.parametrize(('prefix', 'section'), [
    ('c50_solo', '_repeatability_proxy'),
    ('s080_solo', '_repeatability_0_80'),
])
@pytest.mark.parametrize(('last_labels', 'common', 'identity', 'within_run'), [
    ((BUILD_B, BUILD_A), BUILD_A, 'CONFLICT', True),
    ((BUILD_A, BUILD_B), BUILD_A, 'CONFLICT', True),
    ((BUILD_B, BUILD_B), BUILD_A, 'CONFLICT', False),
    ((BUILD_A, BUILD_B), None, 'CONFLICT', True),
    (('0.1.0 (123456789a-dirty)', BUILD_A), BUILD_A, 'CONFLICT', True),
    ((BUILD_A, BUILD_A), BUILD_A, 'VERIFIED', False),
    ((BUILD_A, None), BUILD_A, 'VERIFIED', False),
    ((None, BUILD_A), BUILD_A, 'VERIFIED', False),
    ((None, None), None, 'UNVERIFIED', False),
    (('0.1.0 (unknown-dirty)', '0.1.0 (editor)'), BUILD_A, 'UNVERIFIED', False),
])
def test_repeatability_checks_build_sources(tmp_path, prefix, section, last_labels, common, identity, within_run):
    write_build_series(tmp_path, prefix, last_labels, common)
    device = read_synthetic_device(tmp_path)
    names = [f'{prefix}_{index}' for index in range(1, 4)]
    assert all(device[name]['physics']['pass'] for name in names)
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert f'Build identity: {identity}' in report
    last_run = names[-1]
    for result in device[section].values():
        conflict = identity == 'CONFLICT'
        assert result['status'] == ('INCOMPLETE' if conflict else 'PASS')
        assert result['pass'] is not conflict
        assert (result['mean'] is None) is conflict
        assert (result['max_dev'] is None) is conflict
        assert len(result['values']) == 3
        build = result['build_identity']
        assert build['status'] == identity
        assert build['within_run_conflicts'] == ([last_run] if within_run else [])
        assert build['between_runs_conflict'] is (conflict and common is not None)
        expected = []
        for name in names:
            run = tmp_path / 'synthetic' / name
            labels = last_labels if name == last_run else (common, common)
            for label, field, file in zip(labels, ('gameSummary.build', 'commit'),
                                          ('metrics.json', 'telemetry/drive-test.csv')):
                if label in (None, '0.1.0 (unknown-dirty)', '0.1.0 (editor)'):
                    continue
                expected.append({'run': name, 'label': label, 'source': field, 'file': str(run / file)})
                assert f'{name}: {field} = {label!r} ({run / file})' in report
        assert build['observations'] == expected
        assert build['missing_runs'] == [name for name in names if not any(o['run'] == name for o in expected)]


def test_repeatability_checks_all_csv_samples_and_scopes_identity(tmp_path):
    write_build_series(tmp_path, 's080_solo', (BUILD_A, BUILD_A), BUILD_A)
    write_build_series(tmp_path, 'c50_solo', (BUILD_B, BUILD_B), BUILD_B)
    shutil.copytree(tmp_path / 'synthetic', tmp_path / 'another-device')
    trace = tmp_path / 'synthetic' / 's080_solo_3' / 'telemetry/drive-test.csv'
    with trace.open(newline='', encoding='utf-8') as stream:
        rows = list(csv.reader(stream))
    rows[-1][-1] = BUILD_B
    with trace.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream).writerows(rows)

    device = read_synthetic_device(tmp_path)
    assert device['s080_solo_3']['physics']['pass']
    for result in device['_repeatability_0_80'].values():
        assert result['status'] == 'INCOMPLETE'
        observations = result['build_identity']['observations']
        assert [o['label'] for o in observations if o['file'] == str(trace)] == [BUILD_A, BUILD_B]
    summary = json.loads((tmp_path / 'gate12-summary.json').read_bytes())
    for series in (device['_repeatability_proxy'], summary['devices']['another-device']['_repeatability_0_80'],
                   summary['devices']['another-device']['_repeatability_proxy']):
        assert all(r['status'] == 'PASS' and r['build_identity']['status'] == 'VERIFIED' for r in series.values())


@pytest.mark.parametrize(('prefix', 'section'), [
    ('c50_solo', '_repeatability_proxy'),
    ('s080_solo', '_repeatability_0_80'),
])
@pytest.mark.parametrize(('case', 'valid_runs'), [
    ('distinct', 3), ('renamed', 2), ('reserialized', 2), ('all-copied', 1),
    ('decimal', 2), ('exponent', 2), ('signed-zero-time', 2), ('different-number', 3),
])
def test_repeatability_counts_decoded_csv_once(tmp_path, prefix, section, case, valid_runs):
    names = [f'{prefix}_{index}' for index in range(1, 4)]
    for index, name in enumerate(names):
        write_drive(tmp_path, name, proxy=prefix == 'c50_solo', step_us=10 + index)
    paths = [tmp_path / 'synthetic' / name / 'telemetry/drive-test.csv' for name in names]
    shutil.copytree(tmp_path / 'synthetic', tmp_path / 'another-device')
    if case != 'distinct':
        paths[2] = paths[2].rename(paths[2].with_name('drive-renamed.csv'))
        if case in {'reserialized', 'decimal', 'exponent', 'signed-zero-time', 'different-number'}:
            with paths[0].open(newline='', encoding='utf-8') as stream:
                rows = list(csv.reader(stream))
            if case != 'reserialized':
                field, value = {
                    'decimal': ('step_us', '10.0'),
                    'exponent': ('step_us', '1e1'),
                    'signed-zero-time': ('t', '-0e0'),
                    'different-number': ('step_us', '10.000000000000002'),
                }[case]
                rows[1][rows[0].index(field)] = value
            with paths[2].open('w', newline='', encoding='utf-8') as stream:
                csv.writer(stream, quoting=csv.QUOTE_ALL, lineterminator='\n').writerows(rows)
            assert paths[0].read_bytes() != paths[2].read_bytes()
        else:
            shutil.copyfile(paths[0], paths[2])
    if case == 'all-copied':
        shutil.copyfile(paths[0], paths[1])

    device = read_synthetic_device(tmp_path)
    for name in names:
        assert device[name]['physics']['pass']
    if valid_runs < 3:
        assert device[names[0]]['physics'] == device[names[2]]['physics']
    statuses = {3: 'PASS', 2: 'INCOMPLETE', 1: 'INCOMPLETE'}
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    device_report = report.split('## synthetic\n', 1)[1]
    for metric, result in device[section].items():
        assert result['status'] == statuses[valid_runs]
        assert len(result['values']) == valid_runs
        assert len(set(result['values'])) == 1
        excluded = {
            names[index]: f'duplicate CSV records ({paths[index]}); first occurrence: {names[0]} ({paths[0]})'
            for index in range(valid_runs, 3)
        }
        assert result['excluded_runs'] == excluded
        line = next(line for line in device_report.splitlines() if line.startswith(f'- {metric}:'))
        if excluded:
            assert f'{valid_runs}/3 valid runs' in line
            assert all(f'{name}: {reason}' in line for name, reason in excluded.items())
    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    assert all(result['status'] == 'PASS'
               for result in summary['devices']['another-device'][section].values())


@pytest.mark.parametrize('field', ['config_id', 'commit'])
def test_trace_digest_preserves_numeric_looking_text(field):
    header = ['t', 'step_us', field]
    original = [header, ['0', '10', '0123456']]
    rewritten = [header, ['-0e0', '1e1', '123456']]
    assert gate12_telemetry.trace_digest(original) != gate12_telemetry.trace_digest(rewritten)


@pytest.mark.parametrize(('prefix', 'section', 'sample'), [
    ('s080_solo', '_repeatability_0_80', 2001),
    ('c50_solo', '_repeatability_proxy', 1001),
    ('park_flat_solo', None, 2),
])
@pytest.mark.parametrize('delta', [1, -1])
def test_wrong_csv_record_width_excludes_only_affected_run(tmp_path, prefix, section, sample, delta):
    if section:
        names = [f'{prefix}_{index}' for index in range(1, 4)]
        for variation, name in enumerate(names):
            write_drive(tmp_path, name, proxy=prefix == 'c50_solo', variation=variation)
        first = tmp_path / 'synthetic' / names[0] / 'telemetry/drive-test.csv'
        path = tmp_path / 'synthetic' / names[2] / 'telemetry/drive-test.csv'
        shutil.copyfile(first, path)
    else:
        names = ['park_flat_empty', prefix]
        trace = {
            't': range(10), 'x': [0] * 10, 'z': [0] * 10, 'speed_kmh': [0] * 10,
            'parking_in': [1] * 10, 'parking_state': [1] * 10,
        }
        for name in names:
            write_trace(tmp_path, name, trace)
        path = tmp_path / 'synthetic' / prefix / 'telemetry/drive-test.csv'

    with path.open(newline='', encoding='utf-8') as stream:
        rows = list(csv.reader(stream))
    expected = len(rows[0])
    if delta > 0:
        rows[sample].append('0')
    else:
        rows[sample].pop()
    with path.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream).writerows(rows)

    device = read_synthetic_device(tmp_path)
    assert all(device[name]['physics']['pass'] for name in names[:-1])
    physics = device[names[-1]]['physics']
    assert physics['pass'] is False
    assert physics['checks'] == [
        {'metric': 'csv_width', 'value': expected + delta, 'limit': expected, 'pass': False},
    ]
    assert physics['csv_width_error'] == {
        'file': str(path), 'sample': sample, 'expected_fields': expected, 'actual_fields': expected + delta,
    }

    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    run_line = next(line for line in report.splitlines() if line.startswith(f'| {names[-1]} |'))
    assert f'FAIL csv_width | Wrong CSV record width, sample {sample}: ' in run_line
    assert f'expected {expected} fields, read {expected + delta}, {path}' in run_line
    if section:
        for metric, result in device[section].items():
            assert result['status'] == 'INCOMPLETE'
            assert len(result['values']) == 2
            assert result['excluded_runs'] == {names[-1]: 'physics FAIL (csv_width)'}
            line = next(line for line in report.splitlines() if line.startswith(f'- {metric}:'))
            assert '2/3 valid runs' in line and line.endswith('-> INCOMPLETE')


@pytest.mark.parametrize(('prefix', 'section', 'sample', 'replacement', 'reason'), [
    ('s080_solo', '_repeatability_0_80', 2001, b'"1"3', 'expected after'),
    ('s080_solo', '_repeatability_0_80', -1, b'"straight_0_80_0', 'unexpected end of data'),
    ('c50_solo', '_repeatability_proxy', 1001, b'"1"3', 'expected after'),
])
def test_csv_syntax_excludes_only_affected_run(tmp_path, prefix, section, sample, replacement, reason):
    names = [f'{prefix}_{index}' for index in range(1, 4)]
    for variation, name in enumerate(names):
        write_drive(tmp_path, name, proxy=prefix == 'c50_solo', variation=variation, step_us=13)
    control = read_synthetic_device(tmp_path)

    path = tmp_path / 'synthetic' / names[-1] / 'telemetry/drive-test.csv'
    rows = path.read_bytes().splitlines(keepends=True)
    rows[1] = rows[1].replace(b',13,', b',"13",', 1)
    path.write_bytes(b''.join(rows))
    assert read_synthetic_device(tmp_path) == control

    if sample == -1:
        rows[sample] = rows[sample].rstrip(b'\r\n').replace(b',straight_0_80_0', b',' + replacement)
        line = len(rows)
    else:
        rows[sample] = rows[sample].replace(b',13,', b',' + replacement + b',', 1)
        line = sample + 1
    path.write_bytes(b''.join(rows))
    device = read_synthetic_device(tmp_path)
    for name in names[:-1]:
        assert device[name] == control[name]
    physics = device[names[-1]]['physics']
    assert physics['pass'] is False
    error = physics['csv_syntax_error']
    assert error['file'] == str(path)
    assert error['line'] == line
    assert reason in error['reason']
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    run_line = next(row for row in report.splitlines() if row.startswith(f'| {names[-1]} |'))
    assert 'FAIL csv_syntax' in run_line
    assert f'line {line}' in run_line and str(path) in run_line and reason in run_line
    for metric, result in device[section].items():
        assert result['status'] == 'INCOMPLETE'
        assert result['values'] == control[section][metric]['values'][:2]
        assert result['excluded_runs'] == {names[-1]: 'physics FAIL (csv_syntax)'}
        metric_line = next(row for row in report.splitlines() if row.startswith(f'- {metric}:'))
        assert '2/3 valid runs' in metric_line and metric_line.endswith('-> INCOMPLETE')


def test_repeatability_scopes_shared_trace_digests_to_each_series():
    device = {}
    trace_digests = {}
    prefixes = ('c50_solo_', 's080_solo_')
    for prefix in prefixes:
        for index in range(1, 4):
            name = f'{prefix}{index}'
            device[name] = {'telemetry_csv': name, 'physics': {'pass': True, 't_0_60_s': 10}}
            trace_digests[name] = bytes([index])

    for prefix in prefixes:
        result = gate12_telemetry.analyse_repeatability(device, prefix, ('t_0_60_s',), trace_digests)
        assert result['t_0_60_s']['status'] == 'PASS'


@pytest.mark.parametrize('bad_name', ['drive-a.csv', 'drive-z.csv'])
@pytest.mark.parametrize('nested', [False, True])
def test_ambiguous_telemetry_excludes_only_affected_run(tmp_path, bad_name, nested):
    for index in (1, 2, 3):
        write_drive(tmp_path, f's080_solo_{index}', proxy=False, variation=index)
    write_drive(tmp_path, 's080_empty', proxy=False, fault='failed')
    telemetry = tmp_path / 'synthetic/s080_solo_1/telemetry'
    good_name = 'drive-z.csv' if bad_name == 'drive-a.csv' else 'drive-a.csv'
    candidate_dir = telemetry / 'pull' if nested else telemetry
    candidate_dir.mkdir(exist_ok=True)
    candidates = [
        telemetry.joinpath('drive-test.csv').rename(telemetry / good_name),
        candidate_dir / bad_name,
    ]
    shutil.copyfile(tmp_path / 'synthetic/s080_empty/telemetry/drive-test.csv', candidates[1])
    (telemetry.parent / 'metrics.json').write_text('{"pssMb": 42}', encoding='utf-8')

    device = read_synthetic_device(tmp_path)
    run = device['s080_solo_1']
    assert run['pssMb'] == 42
    assert 'telemetry_csv' not in run
    assert run['telemetry_candidates'] == sorted(map(str, candidates))
    assert run['physics']['pass'] is False
    assert 'stop_distance_m' not in run['physics']
    for metric, result in device['_repeatability_0_80'].items():
        assert result['status'] == 'INCOMPLETE'
        assert result['values'] == [device[f's080_solo_{i}']['physics'][metric] for i in (2, 3)]
        assert result['excluded_runs'] == {'s080_solo_1': 'physics FAIL (ambiguous_telemetry)'}
    assert all(device[f's080_solo_{i}']['physics']['pass'] for i in (2, 3))
    assert 'telemetry_csv' in device['s080_empty']

    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    line = next(line for line in report.splitlines() if line.startswith('| s080_solo_1 |'))
    assert 'FAIL ambiguous_telemetry' in line
    assert 'Ambiguous telemetry' in line
    assert all(str(path) in line for path in candidates)


@pytest.mark.parametrize(('fault', 'distance', 'passed'), [
    ('failed', 61.62, False),
    (None, 41.04, True),
])
def test_single_nested_telemetry_keeps_physics_verdict(tmp_path, fault, distance, passed):
    name = 's080_solo_1'
    write_drive(tmp_path, name, proxy=False, fault=fault)
    telemetry = tmp_path / 'synthetic' / name / 'telemetry'
    nested = telemetry / 'pull'
    nested.mkdir()
    trace = (telemetry / 'drive-test.csv').rename(nested / 'drive-test.csv')
    (telemetry / 'drive-directory.csv').mkdir()

    run = read_synthetic_device(tmp_path)[name]
    assert run['telemetry_csv'] == str(trace)
    assert run['physics']['samples'] == 2900
    assert run['physics']['pass'] is passed
    assert round(run['physics']['stop_distance_m'], 2) == distance


@pytest.mark.parametrize(('config_id', 'fault', 'lock_time', 'error', 'note'), [
    ('straight_0_80_0', None, 0, None, ''),
    ('straight_0_80_0', 'lock', 0.08, None, ''),
    ('straight_0_80_0', 'outside_window', 0, None, ''),
    ('straight_0_80_0', 'NaN', None,
     {'channel': 'front_L_slip', 'reason': 'non_finite', 'sample': 2001, 'value': 'nan'},
     'front_L_slip: sample 2001: nan (non-finite)'),
    ('straight_0_80_0', 'inf', None,
     {'channel': 'front_L_slip', 'reason': 'non_finite', 'sample': 2001, 'value': 'inf'},
     'front_L_slip: sample 2001: inf (non-finite)'),
    ('straight_0_80_0', '-inf', None,
     {'channel': 'front_L_slip', 'reason': 'non_finite', 'sample': 2001, 'value': '-inf'},
     'front_L_slip: sample 2001: -inf (non-finite)'),
    ('straight_0_80_0', 'missing', None,
     {'channel': 'front_L_slip', 'reason': 'missing_column'}, 'front_L_slip: missing column'),
    (None, 'lock', None,
     {'channel': 'config_id', 'reason': 'missing_column'}, 'config_id: missing column'),
    ('archive', None, None,
     {'channel': 'config_id', 'reason': 'unknown_configuration'}, 'config_id: unknown configuration'),
    ('straight_0_80_0', 'missing_config_sample', None,
     {'channel': 'config_id', 'reason': 'unknown_configuration'}, 'config_id: unknown configuration'),
    ('straight_0_80_0', 'all_invalid', None,
     {'channel': 'front_L_slip', 'reason': 'non_finite', 'sample': 1983, 'value': 'nan'},
     'front_L_slip: sample 1983: nan (non-finite)'),
    ('tractor_4x2_generic', None, 0, None, ''),
    ('tractor_4x2_generic', 'missing_trailer', None,
     {'channel': 'T_axle3_R_slip', 'reason': 'missing_column'}, 'T_axle3_R_slip: missing column'),
])
def test_straight_wheel_slip_evidence(tmp_path, config_id, fault, lock_time, error, note):
    for index in (1, 2):
        write_drive(tmp_path, f's080_solo_{index}', proxy=False, step_us=10 + index)
    write_drive(tmp_path, 's080_solo_3', proxy=False, slip_fault=fault, config_id=config_id)

    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    device = summary['devices']['synthetic']
    physics = device['s080_solo_3']['physics']
    passing = lock_time == 0
    expected_status = 'PASS' if passing else 'INCOMPLETE'
    assert physics['pass'] is passing
    assert physics['wheel_slip_coverage'] == ('COMPLETE' if error is None else 'INCOMPLETE')
    assert physics.get('wheel_lock_time_s') == (None if lock_time is None else pytest.approx(lock_time))
    assert physics['samples'] == 2900
    assert physics['stop_distance_m'] == pytest.approx(41.041222)
    assert {key: (result['status'], len(result['values']))
            for key, result in device['_repeatability_0_80'].items()} == {
                key: (expected_status, 3 if passing else 2) for key in ('t_0_60_s', 't_0_80_s')
            }
    if error is not None:
        assert error in physics['wheel_slip_data_errors']
        expected_observed = None if fault == 'all_invalid' else pytest.approx(0.08 if fault == 'lock' else 0)
        assert physics.get('observed_wheel_lock_time_s') == expected_observed
        report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
        assert 'wheel slip coverage INCOMPLETE' in report
        assert note in report


@pytest.mark.parametrize(('prefix', 'section', 'diagnostic'), [
    ('s080_solo', '_repeatability_0_80', 't_0_80_s'),
    ('c50_solo', '_repeatability_proxy', 'speed_mean_kmh'),
])
@pytest.mark.parametrize(('fault', 'errors', 'notes'), [
    ({}, [], []),
    ({'vel_y': 1}, [], []),
    ({'vel_y': 'NaN'}, [{'axis': 'vel_y', 'reason': 'non_finite', 'sample': 1001, 'value': 'nan'}],
     ['vel_y: sample 1001: nan (non-finite)']),
    ({'vel_x': 'Inf', 'vel_z': '-Inf'},
     [{'axis': 'vel_x', 'reason': 'non_finite', 'sample': 1001, 'value': 'inf'},
      {'axis': 'vel_z', 'reason': 'non_finite', 'sample': 1001, 'value': '-inf'}],
     ['vel_x: sample 1001: inf (non-finite)', 'vel_z: sample 1001: -inf (non-finite)']),
    ({'vel_y': None}, [{'axis': 'vel_y', 'reason': 'missing_column'}], ['vel_y: missing column']),
    ({'vel_x': None, 'vel_y': None, 'vel_z': None},
     [{'axis': axis, 'reason': 'missing_column'} for axis in ('vel_x', 'vel_y', 'vel_z')],
     [f'{axis}: missing column' for axis in ('vel_x', 'vel_y', 'vel_z')]),
], ids=['complete', 'spike', 'nan', 'infinity', 'missing-axis', 'legacy'])
def test_velocity_step_controls_repeatability(tmp_path, prefix, section, diagnostic, fault, errors, notes):
    for index in (1, 2, 3):
        write_drive(tmp_path, f'{prefix}_{index}', proxy=prefix == 'c50_solo',
                    velocity_fault=fault if index == 3 else None, step_us=10 + index)

    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    device = summary['devices']['synthetic']
    physics = device[f'{prefix}_3']['physics']
    check = next(check for check in physics['checks'] if check['metric'] == 'max_dv_step_ms')
    assert check['pass'] is (not fault)
    assert physics['pass'] is (not fault)
    assert physics[diagnostic] == device[f'{prefix}_1']['physics'][diagnostic]
    assert physics.get('velocity_data_errors', []) == errors
    if errors:
        assert check['value'] is None
    elif prefix == 's080_solo':
        assert check['value'] == pytest.approx(1.0001 if fault else 0.0600, abs=0.00005)
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    run_line = next(line for line in report.splitlines() if line.startswith(f'| {prefix}_3 |'))
    for note in notes:
        assert note in run_line
    for metric, result in device[section].items():
        report_line = next(line for line in report.splitlines() if line.startswith(f'- {metric}:'))
        if fault:
            assert result['status'] == 'INCOMPLETE'
            assert len(result['values']) == 2
            assert result['excluded_runs'][f'{prefix}_3'] == 'physics FAIL (max_dv_step_ms)'
            assert '2/3 valid runs' in report_line and report_line.endswith('-> INCOMPLETE')
        else:
            assert result['status'] == 'PASS'
            assert len(result['values']) == 3
            assert report_line.endswith('-> PASS')


@pytest.mark.parametrize(('field', 'placement', 'spike'), [
    ('vel_y', 'before', True),
    ('vel_y', 'after', True),
    ('vel_y', 'after', False),
    ('t', 'after', False),
], ids=['vel-y-before', 'vel-y-after', 'vel-y-identical', 'time-identical'])
def test_straight_rejects_duplicate_csv_header(tmp_path, field, placement, spike):
    for index in (1, 2, 3):
        write_drive(tmp_path, f's080_solo_{index}', proxy=False,
                    velocity_fault={'vel_y': 1} if index == 3 and spike else None, step_us=10 + index)
    name = 's080_solo_3'
    path = tmp_path / 'synthetic' / name / 'telemetry' / 'drive-test.csv'
    with path.open(newline='', encoding='utf-8') as stream:
        header, *rows = csv.reader(stream)
    original = header.index(field)
    duplicate = 0 if placement == 'before' else len(header)
    positions = [1, original + 2] if duplicate == 0 else [original + 1, duplicate + 1]
    header.insert(duplicate, field)
    for row in rows:
        row.insert(duplicate, '0' if spike else row[original])
    with path.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream).writerows([header, *rows])

    device = read_synthetic_device(tmp_path)
    third = device[name]['physics']
    assert Path(device[name]['telemetry_csv']) == path
    assert third['pass'] is False
    assert third['samples'] == 2900
    assert third['header_errors'] == [{'field': field, 'columns': positions}]
    assert 'max_dv_step_ms' not in third
    assert all(device[f's080_solo_{index}']['physics']['pass'] for index in (1, 2))
    for result in device['_repeatability_0_80'].values():
        assert result['status'] == 'INCOMPLETE'
        assert len(result['values']) == 2
        assert result['excluded_runs'] == {name: 'physics FAIL (csv_header)'}
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    run_line = next(line for line in report.splitlines() if line.startswith(f'| {name} |'))
    assert str(path) in run_line
    assert f"{field!r} (columns {positions[0]}, {positions[1]})" in run_line
    assert '| FAIL csv_header |' in run_line
    assert report.count('2/3 valid runs') == 2


def circle_trace(coupled, error):
    t = np.arange(1200) / 100
    theta = t / 6
    trace = {
        't': t,
        'x': 10 * np.cos(theta),
        'z': 10 * np.sin(theta),
        'speed_kmh': np.full_like(t, 40),
        'vel_x': -10 / 6 * np.sin(theta),
        'vel_y': np.zeros_like(t),
        'vel_z': 10 / 6 * np.cos(theta),
        'articulation_deg': np.zeros_like(t),
    }
    if coupled is not None:
        trace['coupled'] = np.broadcast_to(coupled, t.shape).astype(float)
    if error is not None:
        trace['fifth_wheel_err_mm'] = np.full_like(t, error)
    return trace


def write_trace(root, run, trace):
    path = root / 'synthetic' / run / 'telemetry' / 'drive-test.csv'
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open('w', newline='', encoding='utf-8') as f:
        writer = csv.writer(f)
        writer.writerow(trace)
        writer.writerows(zip(*trace.values()))


@pytest.mark.parametrize(('name', 'target_kmh'), [('c50_empty', 40), ('c25_solo', 25)])
def test_invalid_circle_time_for_other_runs(tmp_path, name, target_kmh):
    trace = circle_trace(1, 0)
    trace['speed_kmh'].fill(target_kmh)
    write_trace(tmp_path, name, trace)
    assert read_synthetic_device(tmp_path)[name]['physics']['pass']

    trace['t'][-1] = trace['t'][-2]
    write_trace(tmp_path, name, trace)
    run = read_synthetic_device(tmp_path)[name]
    assert not run['physics']['pass']
    assert run['physics']['circle_time_error'] == {
        'field': 't', 'reason': 'duplicate_time', 'sample': len(trace['t']),
        'value': str(trace['t'][-1]), 'file': run['telemetry_csv'],
    }


def test_parking_rejects_duplicate_csv_header(tmp_path):
    name = 'park_flat_solo'
    path = tmp_path / 'synthetic' / name / 'telemetry' / 'drive-test.csv'
    path.parent.mkdir(parents=True)
    fields = ['t', 'x', 'z', 'speed_kmh', 'vel_x', 'vel_y', 'vel_z',
              'parking_in', 'parking_state', 'parking_state']
    with path.open('w', newline='', encoding='utf-8') as stream:
        writer = csv.writer(stream)
        writer.writerow(fields)
        writer.writerows([i, 0, 0, 0, 0, 0, 0, 1, 0, 1] for i in range(10))

    run = read_synthetic_device(tmp_path)[name]
    assert Path(run['telemetry_csv']) == path
    assert run['physics']['pass'] is False
    assert run['physics']['header_errors'] == [{'field': 'parking_state', 'columns': [9, 10]}]
    assert 'parking_brake_coverage' not in run['physics']
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert f"Duplicate CSV header fields: 'parking_state' (columns 9, 10), {path}" in report


@pytest.mark.parametrize(
    ('changes', 'confirmed', 'first_bad'),
    [
        ({}, 326, None),
        ({'t': (120, 129)}, 326, None),
        ({'parking_in': (slice(120, 130), 0), 'parking_state': (slice(120, 130), 0)},
         316, ('parking_in', 120, 0, 'not_applied')),
        ({'parking_in': (slice(None), 0), 'parking_state': (slice(None), 0)},
         0, ('parking_in', 5, 0, 'not_applied')),
        ({'parking_in': None}, 0, ('parking_in', 5, None, 'missing_column')),
        ({'parking_state': None}, 0, ('parking_state', 5, None, 'missing_column')),
        ({'parking_in': (5, np.nan)}, 325, ('parking_in', 5, 'nan', 'non_finite')),
        ({'parking_state': (330, np.inf)}, 325, ('parking_state', 330, 'inf', 'non_finite')),
        ({'parking_in': (10, -np.inf)}, 325, ('parking_in', 10, '-inf', 'non_finite')),
        ({'parking_state': (120, np.nan)}, 325, ('parking_state', 120, 'nan', 'non_finite')),
        ({'parking_in': (20, 0.5)}, 325, ('parking_in', 20, 0.5, 'out_of_range')),
        ({'parking_state': (20, 1.01)}, 325, ('parking_state', 20, 1.01, 'out_of_range')),
        ({'parking_state': (20, -0.01)}, 325, ('parking_state', 20, -0.01, 'out_of_range')),
        ({'parking_state': (20, 0.05)}, 325, ('parking_state', 20, 0.05, 'not_applied')),
        ({'parking_state': (slice(None), 0.051)}, 326, None),
        ({'parking_in': (slice(0, 5), 0), 'parking_state': (slice(0, 5), 0)}, 326, None),
        ({'parking_in': (125, 0), 'parking_state': (120, 0)},
         324, ('parking_state', 120, 0, 'not_applied')),
    ],
)
def test_parking_brake_report(tmp_path, changes, confirmed, first_bad):
    name = 'park_flat_solo'
    t = np.arange(10, 341)
    trace = {'t': t, **{key: np.zeros(t.size) for key in ('x', 'z', 'speed_kmh', *gate12_telemetry.VELOCITY_AXES)},
             'parking_in': np.ones(t.size), 'parking_state': np.ones(t.size)}
    for field, change in changes.items():
        if change is None:
            del trace[field]
        else:
            index, value = change
            trace[field][index] = value
    write_trace(tmp_path, name, trace)

    gate12_telemetry.main(str(tmp_path))

    json_report = (tmp_path / 'gate12-summary.json').read_text(encoding='utf-8')
    assert not re.search(r'\b(?:NaN|Infinity)\b', json_report)
    run = json.loads(json_report)['devices']['synthetic'][name]
    physics = run['physics']
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    coverage = physics['parking_brake_coverage']
    assert (coverage['confirmed_samples'], coverage['window_samples']) == (confirmed, 326)
    assert f'parking brake {confirmed}/326 confirmed' in report
    assert physics['pass'] is (first_bad is None)
    assert physics['drift_m'] == physics['max_speed_kmh'] == physics['max_dv_step_ms'] == 0
    if first_bad is None:
        assert coverage['first_bad_sample'] is None
        assert '| PASS |' in report
    else:
        field, index, value, reason = first_bad
        file = run['telemetry_csv']
        assert coverage['first_bad_sample'] == {
            'sample': index + 1, 't_s': index + 10, 'field': field,
            'value': value, 'reason': reason, 'file': file,
        }
        assert '| FAIL parking_brake_confirmed |' in report
        detail = field if value is None else f'{field} = {float(value) if isinstance(value, int) else value}'
        assert f"{detail} ({reason.replace('_', ' ')}), sample {index + 1}, t={index + 10}.0 s, {file}" in report


@pytest.mark.parametrize('samples', [0, 5])
def test_parking_brake_requires_nonempty_window(samples):
    trace = {'t': np.arange(samples), **{key: np.zeros(samples) for key in ('x', 'z', 'speed_kmh')},
             'parking_in': np.ones(samples), 'parking_state': np.ones(samples)}
    physics = gate12_telemetry.analyse_run('park_flat_solo', trace, 0)
    assert not physics['pass']
    assert physics['parking_brake_coverage'] == {
        'confirmed_samples': 0, 'window_samples': 0, 'first_bad_sample': None,
    }


@pytest.mark.parametrize(
    ('index', 'stamp', 'reason'),
    [
        (120, '4', 'time_reversal'),
        (120, 'NaN', 'non_finite'),
        (120, 'inf', 'non_finite'),
        (120, '-inf', 'non_finite'),
        (120, '', 'empty_value'),
        (120, 'broken', 'invalid_number'),
        (2, 'NaN', 'non_finite'),
        (0, '', 'empty_value'),
        (330, 'NaN', 'non_finite'),
        (None, None, 'missing_column'),
    ],
)
def test_invalid_parking_time_report(tmp_path, index, stamp, reason):
    name = 'park_flat_solo'
    samples = 331
    brake = np.ones(samples)
    brake[120] = 0
    trace = {key: np.zeros(samples) for key in ('x', 'z', 'speed_kmh')}
    trace.update(parking_in=brake, parking_state=brake)
    if index is not None:
        trace['t'] = np.arange(samples).astype(str)
        trace['t'][index] = stamp
    write_trace(tmp_path, name, trace)

    completed = subprocess.run(
        [sys.executable, '-B', gate12_telemetry.__file__, str(tmp_path)],
        capture_output=True, check=False,
    )
    assert completed.returncode == 0, completed.stderr
    assert not completed.stderr
    json_report = (tmp_path / 'gate12-summary.json').read_text(encoding='utf-8')
    run = json.loads(json_report, parse_constant=lambda value: pytest.fail(value))['devices']['synthetic'][name]
    physics = run['physics']
    assert physics['pass'] is False
    assert physics['samples'] == samples
    assert physics['span_s'] is None
    assert 'parking_brake_coverage' not in physics
    file = run['telemetry_csv']
    sample = index + 1 if index is not None else None
    expected = {'field': 't', 'reason': reason, 'sample': sample, 'value': stamp, 'file': file}
    if sample is None:
        expected['location'] = 'CSV header'
    assert physics['parking_time_error'] == expected

    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    location = f'sample {sample}' if sample is not None else 'CSV header'
    assert f"| FAIL | t ({reason.replace('_', ' ')}), {location}, {file} |" in report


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


@pytest.mark.parametrize(('field', 'value', 'seeded', 'run'), [
    ('x', '', False, 'c50_solo_3'),
    ('x', '', True, 'c50_solo_3'),
    ('z', 'NaN', False, 'c50_solo_3'),
    ('x', '+inf', True, 'c50_solo_3'),
    ('z', '-inf', False, 'c50_solo_3'),
    ('z', None, True, 'c50_solo_3'),
    ('x', None, False, 'c50_solo_3'),
    ('z', '', True, 'c50_40t'),
])
def test_invalid_circle_position_excludes_only_bad_run(tmp_path, field, value, seeded, run):
    for index in range(1, 4):
        write_drive(tmp_path, f'c50_solo_{index}', proxy=True, variation=index - 2)
    if run == 'c50_40t':
        write_trace(tmp_path, run, circle_trace(1, 0))
    path = tmp_path / 'synthetic' / run / 'telemetry' / 'drive-test.csv'
    md_path = tmp_path / 'gate12-summary.md'
    json_path = tmp_path / 'gate12-summary.json'
    if seeded:
        control = read_synthetic_device(tmp_path)
        assert control[run]['physics']['pass']
        assert all(metric['status'] == 'PASS' for metric in control['_repeatability_proxy'].values())
        assert control['c50_solo_3']['physics']['path_radius_m']['fit'] == pytest.approx(50)
        old_reports = (md_path.read_bytes(), json_path.read_bytes())

    with path.open(newline='', encoding='utf-8') as stream:
        header, *rows = csv.reader(stream)
    column = header.index(field)
    sample = 1101 if run == 'c50_40t' else 1401
    stamp = rows[sample - 1][0]
    if value is None:
        header.pop(column)
        for row in rows:
            row.pop(column)
    else:
        rows[sample - 1][column] = value
    with path.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream).writerows([header, *rows])

    device = read_synthetic_device(tmp_path)
    if seeded:
        assert md_path.read_bytes() != old_reports[0]
        assert json_path.read_bytes() != old_reports[1]
    good_runs = [device[f'c50_solo_{i}']['physics'] for i in (1, 2)]
    for physics in good_runs:
        assert physics['pass']
        assert physics['path_radius_m']['fit'] == pytest.approx(50)
    physics = device[run]['physics']
    assert not physics['pass']
    assert 'path_radius_m' not in physics
    assert 'position_coverage' in [check['metric'] for check in physics['checks'] if not check['pass']]
    error = {'field': field, 'file': device[run]['telemetry_csv'], 'value': value}
    if value is None:
        error.update(reason='missing_column', location='CSV header', sample=None)
        detail = f'{field} (missing column), CSV header'
    else:
        error.update(reason='non_finite', sample=sample, t_s=stamp)
        detail = f'{field} = {value!r} (non finite), sample {sample}, t={stamp} s'
    assert physics['circle_position_errors'] == [error]
    report = md_path.read_text(encoding='utf-8')
    assert f'{detail}, {error["file"]} |' in report
    for metric, repeat in device['_repeatability_proxy'].items():
        if run == 'c50_40t':
            assert repeat['status'] == 'PASS'
            assert physics['articulation_deg']['max_abs'] == 0
        else:
            assert repeat['status'] == 'INCOMPLETE'
            assert repeat['values'] == [good[metric] for good in good_runs]
            assert list(repeat['excluded_runs']) == [run]
            line = next(line for line in report.splitlines() if line.startswith(f'- {metric}:'))
            assert '2/3 valid runs' in line and line.endswith('-> INCOMPLETE')


@pytest.mark.parametrize(('run', 'healthy_run'), [('c50_empty', 'c50_40t'), ('c50_40t', 'c50_empty')])
@pytest.mark.parametrize(('angle', 'sample'), [
    (None, None), ('', 1001), ('NaN', 1004), ('inf', 1199), ('-inf', 1200), ('NaN', 1000),
])
def test_circle_requires_finite_articulation_in_steady_window(tmp_path, run, healthy_run, angle, sample):
    trace = circle_trace(1, 0)
    trace['articulation_deg'][:] = -4
    write_trace(tmp_path, healthy_run, trace)
    if angle is None:
        del trace['articulation_deg']
    else:
        trace['articulation_deg'] = trace['articulation_deg'].astype(object)
        trace['articulation_deg'][sample - 1] = angle
        if 1001 <= sample < 1200:
            trace['articulation_deg'][-1] = 'NaN'
    write_trace(tmp_path, run, trace)

    device = read_synthetic_device(tmp_path)
    healthy = device[healthy_run]['physics']
    assert healthy['pass']
    assert healthy['articulation_deg'] == {'mean': -4, 'std': 0, 'max_abs': 4}
    physics = device[run]['physics']
    if sample == 1000:
        assert physics == healthy
        return

    assert not physics['pass']
    assert 'articulation_deg' not in physics
    assert physics['fifth_wheel_err_mm_max'] == 0
    assert [c['metric'] for c in physics['checks'] if not c['pass']] == ['articulation_coverage']
    source = device[run]['telemetry_csv']
    error = {'field': 'articulation_deg', 'file': source}
    if sample is None:
        error.update(reason='missing_column', location='CSV header')
        detail = 'articulation_deg (missing column), CSV header'
    else:
        time = str(trace['t'][sample - 1])
        error.update(reason='non_finite', sample=sample, t_s=time)
        detail = f'articulation_deg (non finite), sample {sample}, t={time} s'
    assert physics['circle_articulation_error'] == error
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert f'FAIL articulation_coverage |' in report
    assert f'{detail}, {source} |' in report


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



ROOT = Path(__file__).resolve().parents[2]


def test_straight_presets_match_phone_plan():
    producer = (ROOT / 'scripts/gate12-phone.ps1').read_text(encoding='utf-8-sig')
    phone_runs = dict(re.findall(
        r"n = '([^']+)';[^\n]*ap = 'straight080';[^\n]*tr = '([^']+)'", producer
    ))
    expected = {'solo': 'solo', 'empty': 'empty', '40': '40t'}
    assert phone_runs
    assert {name: gate12_telemetry.straight_preset(name) for name in phone_runs} == {
        name: expected[trailer] for name, trailer in phone_runs.items()
    }


@pytest.mark.parametrize(('name', 'runner_variant', 'launch_seconds'), [
    ('s080_solo_1', 'solo', 14),
    ('s080_empty', 'empty', 26),
    ('s080_40t', 'laden40', 48),
])
def test_straight_bands_match_runner_scenario(name, runner_variant, launch_seconds):
    scenario = ROOT / 'tests/physics/scenarios/straight_0_80_0.json'
    checks = json.loads(scenario.read_text(encoding='utf-8'))['checks']
    limits = {(c['metric'], c.get('arg')): f"{c['min']}..{c['max']}"
              for c in checks if c.get('variant') == runner_variant and 'min' in c and 'max' in c}

    result = gate12_telemetry.analyse_straight(name, straight_trace(launch_seconds, runner_variant != 'solo'))
    bands = {c['metric']: c['limit'] for c in result['checks']}
    assert bands['t_0_60_s'] == limits['time_to_kmh', 60]
    assert bands['t_0_80_s'] == limits['time_to_kmh', 80]
    assert bands['stop_distance_m'] == limits['stop_distance_m', None]
    assert result['pass']


def straight_trace(launch_seconds, combination):
    dt = 0.01
    elapsed = np.arange(0, launch_seconds + 9, dt) - 1
    braking = elapsed >= launch_seconds + 4
    speed = 80 * np.minimum(np.clip(elapsed / launch_seconds, 0, 1),
                            np.clip(1 - (elapsed - launch_seconds - 4) / 3.6, 0, 1))
    trace = {
        't': elapsed + 1,
        'x': np.cumsum(speed / 3.6 * dt),
        'z': np.zeros_like(elapsed),
        'speed_kmh': speed,
        'vel_x': speed / 3.6,
        'vel_y': np.zeros_like(elapsed),
        'vel_z': np.zeros_like(elapsed),
        'throttle_in': ((elapsed >= 0) & ~braking).astype(int),
        'brake_in': (braking | (elapsed < 0)).astype(int),
        'config_id': np.full(elapsed.size, 'straight_0_80_0'),
        **dict.fromkeys(TRACTOR_SLIPS + (TRAILER_SLIPS if combination else ()), np.zeros_like(elapsed)),
    }
    if combination:
        trace.update(coupled=np.ones_like(elapsed), fifth_wheel_err_mm=np.full_like(elapsed, 0.17),
                     articulation_deg=np.full_like(elapsed, 0.2))
    return trace


@pytest.mark.parametrize(('run', 'launch_seconds'), [('s080_empty', 26), ('s080_40t', 48)])
@pytest.mark.parametrize(('updates', 'offset', 'expected'), [
    ({}, None, {}),
    ({'fifth_wheel_err_mm': 7, 'articulation_deg': -3}, None,
     {'fifth_wheel_err_mm': 'out_of_range', 'articulation_deg': 'out_of_range'}),
    ({'coupled': 0}, None, {'coupled': 'not_coupled'}),
    ({'coupled': None}, None, {'coupled': 'missing_column'}),
    ({'coupled': 0}, 'braking', {'coupled': 'not_coupled'}),
    ({'coupled': 0.75}, 'launch', {'coupled': 'not_coupled'}),
    ({'coupled': 'nan'}, 'stop', {'coupled': 'non_finite'}),
    ({'fifth_wheel_err_mm': None, 'articulation_deg': None}, None,
     {'fifth_wheel_err_mm': 'missing_column', 'articulation_deg': 'missing_column'}),
    ({'fifth_wheel_err_mm': '', 'articulation_deg': 'inf'}, 'braking',
     {'fifth_wheel_err_mm': 'non_finite', 'articulation_deg': 'non_finite'}),
    ({'fifth_wheel_err_mm': '-inf', 'articulation_deg': ''}, 'launch',
     {'fifth_wheel_err_mm': 'non_finite', 'articulation_deg': 'non_finite'}),
    ({'coupled': 0, 'fifth_wheel_err_mm': 'nan', 'articulation_deg': 'nan'}, 'outside', {}),
])
def test_straight_combination_report(tmp_path, run, launch_seconds, updates, offset, expected):
    trace = straight_trace(launch_seconds, combination=True)
    control = gate12_telemetry.analyse_straight(run, trace)
    launch = int(np.flatnonzero(trace['throttle_in'])[0])
    braking = int(np.flatnonzero(trace['brake_in'][launch:])[0]) + launch
    stop = int(np.flatnonzero(trace['speed_kmh'][braking:] / 3.6 < 0.05)[0]) + braking
    indices = {'launch': launch, 'braking': braking + 5, 'stop': stop}
    for channel, value in updates.items():
        if value is None:
            del trace[channel]
        elif offset is None:
            trace[channel][:] = value
        else:
            trace[channel] = trace[channel].astype(object)
            trace[channel][[launch - 1, stop + 1] if offset == 'outside' else indices[offset]] = value
    write_trace(tmp_path, run, trace)
    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    physics = summary['devices']['synthetic'][run]['physics']
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert control['pass'] and physics['pass'] is (not expected)
    errors = physics.get('combination_data_errors', [])
    assert {error['channel']: error['reason'] for error in errors} == expected
    for error in errors:
        channel, reason = error['channel'], error['reason'].replace('_', ' ')
        if error['reason'] == 'missing_column':
            assert error == {'channel': channel, 'reason': 'missing_column'}
            assert f'{channel}: missing column' in report
        else:
            sample = indices.get(offset, launch) + 1
            assert error['sample'] == sample
            assert f"{channel}: sample {sample}: {error['value']} ({reason})" in report
    for metric in ('stop_distance_m', 'stop_time_s', 'mfdd_ms2', 'wheel_lock_time_s',
                   'wheel_slip_coverage', 't_0_80_s'):
        assert physics[metric] == control[metric]


def test_straight_combination_requires_stop_sample():
    trace = straight_trace(26, combination=True)
    trace = {key: values[:-200] for key, values in trace.items()}
    result = gate12_telemetry.analyse_straight('s080_empty', trace)
    assert not result['pass']
    assert result['combination_data_errors'] == [{'reason': 'missing_launch_to_stop_window'}]
    assert not next(c for c in result['checks'] if c['metric'] == 'coupling_confirmed')['pass']


@pytest.mark.parametrize(('name', 'preset'), [('s080_solo', 'solo'), ('s080_24t', '24t')])
def test_straight_offline_names(name, preset):
    assert gate12_telemetry.straight_preset(name) == preset


def test_straight_24t_offline_import(tmp_path):
    trace = straight_trace(34, combination=True)
    write_trace(tmp_path, 's080_24t', trace)
    gate12_telemetry.main(str(tmp_path))
    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    result = summary['devices']['synthetic']['s080_24t']['physics']
    assert result['preset'] == '24t'
    assert result['pass']
    assert result['fifth_wheel_err_mm_max'] == 0.17
    assert result['max_abs_articulation_deg'] == 0.2


@pytest.mark.parametrize('name', ['s080_40T', 's080_laden40', 's080_solo_extra', 'S080_40t', 's080'])
def test_summary_reports_unsupported_straight_id_and_source(tmp_path, name):
    csv_path = tmp_path / 'offline' / name / 'telemetry' / 'drive-test.csv'
    csv_path.parent.mkdir(parents=True)
    csv_path.write_text('t\n0\n', encoding='utf-8')

    gate12_telemetry.main(str(tmp_path))

    summary = json.loads((tmp_path / 'gate12-summary.json').read_text(encoding='utf-8'))
    run = summary['devices']['offline'][name]
    assert run['telemetry_csv'] == str(csv_path)
    assert run['physics'] == {
        'preset': None,
        'error': f'Unsupported straight080 run ID {name!r}',
        'checks': [],
        'pass': False,
    }
    report = (tmp_path / 'gate12-summary.md').read_text(encoding='utf-8')
    assert f"FAIL | Unsupported straight080 run ID {name!r} ({csv_path})" in report
