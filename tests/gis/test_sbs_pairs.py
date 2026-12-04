"""ADR 0140: SBS pair composer and world-freshness preflight (synthetic region, no real data)."""
import json
import os
import sys
import time
from pathlib import Path

import pytest
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools/refs'))
import sbs_pairs as S  # noqa: E402

REG = 'test-region'


def _region(tmp: Path, chunk_bytes: int = 4, import_newer: bool = True):
    gen = tmp / f'Data/Regions/{REG}/generated'
    gen.mkdir(parents=True)
    world = tmp / f'Data/raw/derived/{REG}/world'
    world.mkdir(parents=True)
    (world / 'chunk_0_0.glb').write_bytes(b'abcd')
    (tmp / f'Data/Regions/{REG}/overrides.yaml').write_text('a: 1\n', encoding='utf-8')
    manifest = {'chunks': [{'file': f'Data/raw/derived/{REG}/world/chunk_0_0.glb', 'bytes': chunk_bytes}],
                'sources_sha256': {'overrides.yaml': S._sha(tmp / f'Data/Regions/{REG}/overrides.yaml')}}
    (gen / 'world_manifest.json').write_text(json.dumps(manifest), encoding='utf-8')
    inst = tmp / f'game/Assets/_Generated/World/{REG}/Instances.asset'
    inst.parent.mkdir(parents=True)
    inst.write_text('x', encoding='utf-8')
    t = time.time()
    os.utime(world / 'chunk_0_0.glb', (t, t))
    os.utime(inst, (t + 60, t + 60) if import_newer else (t - 600, t - 600))
    return tmp


def test_preflight_ok(tmp_path):
    assert S.preflight(_region(tmp_path), REG) == []


def test_preflight_detects_foreign_derived_build(tmp_path):
    problems = S.preflight(_region(tmp_path, chunk_bytes=5), REG)
    assert any('another build' in p for p in problems)


def test_preflight_detects_old_import_and_changed_overrides(tmp_path):
    root = _region(tmp_path, import_newer=False)
    (root / f'Data/Regions/{REG}/overrides.yaml').write_text('a: 2\n', encoding='utf-8')
    problems = S.preflight(root, REG)
    assert any('import older' in p for p in problems)
    assert any('overrides.yaml' in p for p in problems)


def test_pairs_width_and_before_layout(tmp_path):
    root = tmp_path
    (root / f'Data/Regions/{REG}').mkdir(parents=True)
    Image.new('RGB', (1280, 720), 'blue').save(root / 'photo.png')
    refs = {'references': [{'camera': 'cam-a', 'segment': 'G3-B', 'photo': 'photo.png', 'width': 2048, 'height': 1152,
                            'author': 'x', 'license': 'CC BY-SA 4.0', 'captured_at': '2019-01-01', 'source_id': '1'}]}
    (root / f'Data/Regions/{REG}/sbs_references.json').write_text(json.dumps(refs), encoding='utf-8')
    for d in ('after', 'before'):
        (root / d).mkdir()
        Image.new('RGB', (1280, 720), 'grey').save(root / d / 'cam-a.png')
    one = S.compose_pairs(root / 'after', root / 'out1', root=root, region=REG)
    two = S.compose_pairs(root / 'after', root / 'out2', before=root / 'before', root=root, region=REG)
    assert Image.open(one[0]).size == (960, 270)
    assert Image.open(two[0]).size == (960, 540)


@pytest.mark.parametrize(('filters', 'excluded'), [
    ([], []),
    (['--segment', 'G3-B'], [('cam-other-segment', 'G3-A')]),
    (['--cameras', 'cam-a,cam-b'], [('cam-other', 'G3-B')]),
    (['--segment', 'G3-B', '--cameras', 'cam-a,cam-b'],
     [('cam-a-extra', 'G3-A'), ('cam-other', 'G3-B')]),
])
@pytest.mark.parametrize('missing_input', [None, 'photo', 'before', 'after'])
def test_pairs_require_all_selected(tmp_path, monkeypatch, capsys, filters, excluded, missing_input):
    monkeypatch.setattr(S, 'ROOT', tmp_path)
    region = tmp_path / 'Data' / 'Regions' / S.REGION
    region.mkdir(parents=True)
    refs = [
        {'camera': camera, 'segment': segment, 'photo': f'photo/{camera}.png', 'width': 16, 'height': 9}
        for camera, segment in [('cam-a', 'G3-B'), ('cam-b', 'G3-B'), *excluded]
    ]
    (region / 'sbs_references.json').write_text(json.dumps({'references': refs}), encoding='utf-8')
    for folder in ('photo', 'before', 'after'):
        (tmp_path / folder).mkdir()
        for camera in ('cam-a', 'cam-b'):
            if folder != missing_input or camera != 'cam-b':
                Image.new('RGB', (16, 9)).save(tmp_path / folder / f'{camera}.png')

    out = tmp_path / 'out'
    args = ['pairs', '--renders', str(tmp_path / 'after'), '--before', str(tmp_path / 'before'), *filters]
    expected = ['cam-a.jpg'] if missing_input else ['cam-a.jpg', 'cam-b.jpg']
    assert S.main([*args, '--output', str(out), '--require-all']) == (1 if missing_input else 0)
    assert sorted(p.name for p in out.glob('*.jpg')) == expected
    assert capsys.readouterr().err == ('pairs: 1 cameras without photo/render: cam-b\n' if missing_input else '')

    partial = tmp_path / 'permissive'
    assert S.main([*args, '--output', str(partial)]) == 0
    assert sorted(p.name for p in partial.glob('*.jpg')) == expected


def test_pairs_require_all_rejects_empty_selection(tmp_path, monkeypatch):
    monkeypatch.setattr(S, 'ROOT', tmp_path)
    region = tmp_path / 'Data' / 'Regions' / S.REGION
    region.mkdir(parents=True)
    refs = [{'camera': 'cam-a', 'segment': 'G3-B'}]
    (region / 'sbs_references.json').write_text(json.dumps({'references': refs}), encoding='utf-8')
    empty = tmp_path / 'empty'
    assert S.main(['pairs', '--renders', str(tmp_path / 'after'), '--output', str(empty),
                   '--segment', 'no-such-segment', '--require-all']) == 1
    assert list(empty.glob('*.jpg')) == []
