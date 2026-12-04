import csv
import json

import numpy as np
import pytest

from scripts import gate12_telemetry as telemetry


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
    telemetry.main(str(tmp_path))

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
    physics = telemetry.analyse_run('c50_40t', circle_trace(coupled, 0), 40)
    check = next(check for check in physics['checks'] if check['metric'] == 'coupling_confirmed')
    assert check['value'] == confirmed_samples
    assert physics['pass'] is (confirmed_samples == 200)
