import importlib.util
import json
from pathlib import Path
import re

import numpy as np
import pytest


ROOT = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location('gate12_telemetry', ROOT / 'scripts/gate12_telemetry.py')
telemetry = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(telemetry)


def test_straight_presets_match_phone_plan():
    producer = (ROOT / 'scripts/gate12-phone.ps1').read_text(encoding='utf-8-sig')
    phone_runs = dict(re.findall(
        r"n = '([^']+)';[^\n]*ap = 'straight080';[^\n]*tr = '([^']+)'", producer
    ))
    expected = {'solo': 'solo', 'empty': 'empty', '40': '40t'}
    assert phone_runs
    assert {name: telemetry.straight_preset(name) for name in phone_runs} == {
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

    elapsed = np.arange(0, launch_seconds + 9, 0.1) - 1
    braking = elapsed >= launch_seconds + 4
    speed = 80 * np.minimum(np.clip(elapsed / launch_seconds, 0, 1),
                            np.clip(1 - (elapsed - launch_seconds - 4) / 3.6, 0, 1))
    result = telemetry.analyse_straight(name, {
        't': elapsed + 1,
        'x': np.cumsum(speed / 3.6 * 0.1),
        'z': np.zeros_like(elapsed),
        'speed_kmh': speed,
        'throttle_in': (elapsed >= 0) & ~braking,
        'brake_in': braking | (elapsed < 0),
        'fl_slip': np.zeros_like(elapsed),
    })
    bands = {c['metric']: c['limit'] for c in result['checks']}
    assert bands['t_0_60_s'] == limits['time_to_kmh', 60]
    assert bands['t_0_80_s'] == limits['time_to_kmh', 80]
    assert bands['stop_distance_m'] == limits['stop_distance_m', None]
    assert result['pass']


@pytest.mark.parametrize(('name', 'preset'), [('s080_solo', 'solo'), ('s080_24t', '24t')])
def test_straight_offline_names(name, preset):
    assert telemetry.straight_preset(name) == preset


@pytest.mark.parametrize('name', ['s080_40T', 's080_laden40', 's080_solo_extra', 'S080_40t', 's080'])
def test_summary_reports_unsupported_straight_id_and_source(tmp_path, name):
    csv_path = tmp_path / 'offline' / name / 'telemetry' / 'drive-test.csv'
    csv_path.parent.mkdir(parents=True)
    csv_path.write_text('t\n0\n', encoding='utf-8')

    telemetry.main(str(tmp_path))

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
