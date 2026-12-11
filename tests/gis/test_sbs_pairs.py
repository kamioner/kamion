"""ADR 0140: SBS pair composer and world-freshness preflight (synthetic region, no real data)."""
import hashlib
import json
import os
import struct
import sys
import time
from functools import partial
from pathlib import Path

import pytest
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools/refs'))
import sbs_pairs as S  # noqa: E402

REG = 'test-region'
CHUNK = Path(f'Data/raw/derived/{REG}/world/chunk_0_0.glb')
MANIFEST = Path(f'Data/Regions/{REG}/generated/world_manifest.json')


def _glb(marker: bytes) -> bytes:
    asset = b'{"asset": {"version": "2.0", "generator": "' + marker + b'"}}'
    asset += b' ' * (-len(asset) % 4)
    return struct.pack('<4sIIII', b'glTF', 2, 20 + len(asset), len(asset), 0x4E4F534A) + asset


def _region(tmp: Path, chunk_bytes: int = 72, import_newer: bool = True):
    (tmp / MANIFEST).parent.mkdir(parents=True)
    (tmp / CHUNK).parent.mkdir(parents=True)
    data = _glb(b'AAAA')
    (tmp / CHUNK).write_bytes(data)
    (tmp / f'Data/Regions/{REG}/overrides.yaml').write_text('a: 1\n', encoding='utf-8')
    manifest = {'chunks': [{'file': CHUNK.as_posix(), 'bytes': chunk_bytes,
                            'sha256': hashlib.sha256(data).hexdigest()}],
                'sources_sha256': {'overrides.yaml': S._sha(tmp / f'Data/Regions/{REG}/overrides.yaml')}}
    (tmp / MANIFEST).write_text(json.dumps(manifest), encoding='utf-8')
    inst = tmp / f'game/Assets/_Generated/World/{REG}/Instances.asset'
    inst.parent.mkdir(parents=True)
    inst.write_text('x', encoding='utf-8')
    t = time.time()
    os.utime(tmp / CHUNK, (t, t))
    os.utime(inst, (t + 60, t + 60) if import_newer else (t - 600, t - 600))
    return tmp


def test_preflight_cli_detects_same_size_replacement(tmp_path, monkeypatch, capsys):
    root = _region(tmp_path)
    chunk = root / CHUNK
    expected = hashlib.sha256(chunk.read_bytes()).hexdigest()
    before = chunk.stat()
    monkeypatch.setattr(S, 'preflight', partial(S.preflight, root, REG))
    assert S.main(['preflight']) == 0
    assert capsys.readouterr().out == 'preflight OK\n'

    replacement = _glb(b'BBBB')
    actual = hashlib.sha256(replacement).hexdigest()
    assert actual != expected
    chunk.write_bytes(replacement)
    os.utime(chunk, ns=(before.st_atime_ns, before.st_mtime_ns))
    after = chunk.stat()
    assert after.st_size == before.st_size == 72
    assert after.st_mtime_ns == before.st_mtime_ns
    assert S.main(['preflight']) == 1
    assert capsys.readouterr().out == (
        f'STALE: derived chunk {CHUNK.name}: SHA-256 on disk {actual}, manifest {expected}\n'
        'preflight FAIL\n'
    )


@pytest.mark.parametrize(('hash_fields', 'problem'), [
    ({}, 'missing'),
    ({'sha256': None}, 'invalid'),
    ({'sha256': 'a' * 63}, 'invalid'),
    ({'sha256': 'g' * 64}, 'invalid'),
])
def test_preflight_rejects_missing_or_invalid_sha256(tmp_path, hash_fields, problem):
    root = _region(tmp_path)
    manifest = {'chunks': [{'file': CHUNK.as_posix(), 'bytes': 72, **hash_fields}]}
    (root / MANIFEST).write_text(json.dumps(manifest), encoding='utf-8')
    assert len(problems := S.preflight(root, REG)) == 1
    assert f'derived chunk {CHUNK.name}: {problem} SHA-256 in world_manifest' in problems[0]


def test_preflight_detects_missing_chunk(tmp_path):
    root = _region(tmp_path)
    (root / CHUNK).unlink()
    assert S.preflight(root, REG) == [f'missing derived chunk {CHUNK.as_posix()}']


def test_preflight_detects_foreign_derived_build(tmp_path):
    problems = S.preflight(_region(tmp_path, chunk_bytes=73), REG)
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


@pytest.fixture
def capture_pairs(tmp_path, monkeypatch):
    monkeypatch.setattr(S, 'ROOT', tmp_path)
    region = tmp_path / 'Data' / 'Regions' / S.REGION
    region.mkdir(parents=True)
    refs = [{'camera': 'cam-a', 'photo': 'photo.png', 'width': 16, 'height': 9}]
    (region / 'sbs_references.json').write_text(json.dumps({'references': refs}), encoding='utf-8')
    Image.new('RGB', (16, 9), 'grey').save(tmp_path / 'photo.png')
    for folder, color in [('after', 'blue'), ('before', 'green')]:
        directory = tmp_path / folder
        directory.mkdir()
        Image.new('RGB', (16, 9), color).save(directory / 'cam-a.png')
    return ['pairs', '--renders', str(tmp_path / 'after'), '--before', str(tmp_path / 'before'),
            '--output', str(tmp_path / 'out'), '--label', 'Low-clear', '--capture-labels', '--require-all']


def _capture(directory, name, sha, camera='cam-a', include_digest=True):
    capture = {'status': 'OK', 'git_sha': sha, 'cameras': [camera]}
    if include_digest:
        capture['render_sha256'] = {camera: S._sha(directory / f'{camera}.png')}
    (directory / f'capture-{name}.json').write_text(json.dumps(capture), encoding='utf-8-sig')


@pytest.mark.parametrize(('legacy', 'expected_before'), [
    (None, 'bbbbbbbbbb'), ('no-metadata', 'UNVERIFIED'), ('no-digest', 'UNVERIFIED'),
])
def test_pairs_render_capture_labels(capture_pairs, tmp_path, monkeypatch, legacy, expected_before):
    _capture(tmp_path / 'after', 'a', 'a' * 40)
    if legacy != 'no-metadata':
        _capture(tmp_path / 'before', 'b', 'b' * 40, include_digest=legacy != 'no-digest')
    labels = []
    monkeypatch.setattr(S, '_label', lambda image, label, font: labels.append(label))
    assert S.main(capture_pairs) == 0
    assert labels[1:] == ['Low-clear aaaaaaaaaa cam-a', f'before {expected_before} cam-a']


@pytest.mark.parametrize(('case', 'diagnostic'), [
    ('mixed', 'mixed render captures: git_sha'),
    ('duplicate', 'duplicate camera capture: cam-a'),
    ('changed-after', 'PNG SHA-256 mismatch'),
    ('changed-before', 'PNG SHA-256 mismatch'),
])
def test_pairs_reject_inconsistent_captures(capture_pairs, tmp_path, capsys, case, diagnostic):
    after, before = tmp_path / 'after', tmp_path / 'before'
    _capture(after, 'a', 'a' * 40)
    _capture(before, 'b', 'b' * 40)
    if case == 'mixed':
        Image.new('RGB', (16, 9)).save(after / 'cam-b.png')
        _capture(after, 'other-group', 'c' * 40, 'cam-b')
    elif case == 'duplicate':
        _capture(after, 'other-group', 'a' * 40)
    else:
        directory = after if case == 'changed-after' else before
        Image.new('RGB', (16, 9), 'red').save(directory / 'cam-a.png')
    assert S.main(capture_pairs) == 1
    assert diagnostic in capsys.readouterr().err
    assert list((tmp_path / 'out').glob('*.jpg')) == []


@pytest.mark.parametrize('order', [('cam-a', 'cam-b'), ('cam-b', 'cam-a')])
@pytest.mark.parametrize('bad_archive', ['after', 'before'])
@pytest.mark.parametrize('bad_index', [0, 1])
def test_pairs_reject_entire_batch_on_digest_mismatch(
    capture_pairs, tmp_path, capsys, order, bad_archive, bad_index,
):
    refs = [{'camera': cam, 'photo': 'photo.png', 'width': 16, 'height': 9} for cam in order]
    ref_file = tmp_path / 'Data' / 'Regions' / S.REGION / 'sbs_references.json'
    ref_file.write_text(json.dumps({'references': refs}), encoding='utf-8')
    for folder, sha in [('after', 'a' * 40), ('before', 'b' * 40)]:
        directory = tmp_path / folder
        Image.new('RGB', (16, 9), 'orange').save(directory / 'cam-b.png')
        for cam in order:
            _capture(directory, cam, sha, cam)

    def published(directory):
        return {p.name: S._sha(p) for p in directory.glob('*.jpg')}

    existing = tmp_path / 'out'
    assert S.main(capture_pairs) == 0
    expected = published(existing)
    assert set(expected) == {'cam-a.jpg', 'cam-b.jpg'}
    capsys.readouterr()

    bad, good = order[bad_index], order[1 - bad_index]
    changed = tmp_path / bad_archive / f'{good}.png'
    Image.new('RGB', (16, 9), 'white').save(changed)
    _capture(changed.parent, good, ('a' if bad_archive == 'after' else 'b') * 40, good)
    corrupt = changed.parent / f'{bad}.png'
    Image.new('RGB', (16, 9), 'black').save(corrupt)

    fresh = tmp_path / 'fresh'
    for args in (capture_pairs, [*capture_pairs, '--output', str(fresh)]):
        assert S.main(args) == 1
        report = capsys.readouterr()
        assert report.out == ''
        assert f'{corrupt}: PNG SHA-256 mismatch' in report.err
    assert published(existing) == expected
    assert list(fresh.iterdir()) == []
