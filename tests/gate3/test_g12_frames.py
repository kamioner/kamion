"""Offline B-111 checks for camera IDs before indexing synthetic phone frames."""
from collections import Counter

import pytest
from PIL import Image

from scripts import gate3_evidence


def validate_frame_ids(manifest, entries):
    expected = {camera["id"] for camera in manifest["cameras"]}
    expected.update(manifest.get("reuse_from_control_cameras", []))
    counts = Counter(camera_id for camera_id, _ in entries)
    return {
        "missing": sorted(expected - counts.keys()),
        "foreign": sorted(counts.keys() - expected),
        "repeated": sorted(key for key, count in counts.items() if count > 1),
    }


def check_evidence(manifest, entries):
    issues = validate_frame_ids(manifest, entries)
    if any(issues.values()):
        return {"verdict": "FAIL", **issues}
    return gate3_evidence.check_unique_frames(dict(entries))


@pytest.fixture
def evidence(tmp_path):
    manifest = {
        "cameras": [{"id": "road"}, {"id": "bridge"}],
        "reuse_from_control_cameras": ["control"],
    }
    entries = []
    for index, camera_id in enumerate(("control", "road", "bridge")):
        path = tmp_path / f"{index}.png"
        Image.new("RGB", (16, 16), (90, 110 + index, 130)).save(path)
        entries.append((camera_id, path))
    return manifest, entries


def test_complete_evidence(evidence):
    result = check_evidence(*evidence)
    assert result["verdict"] == "PASS"
    assert result["frames_checked"] == 3


@pytest.mark.parametrize("replacement", ["road", "unknown"])
def test_replaced_id_stops_before_image_check(evidence, replacement, monkeypatch):
    manifest, entries = evidence
    entries[-1] = (replacement, entries[-1][1])
    monkeypatch.setattr(gate3_evidence, "check_unique_frames",
                        lambda files: pytest.fail("invalid IDs reached image check"))
    assert check_evidence(manifest, entries) == {
        "verdict": "FAIL",
        "missing": ["bridge"],
        "foreign": ["unknown"] if replacement == "unknown" else [],
        "repeated": ["road"] if replacement == "road" else [],
    }


def test_complete_ids_with_damaged_png(evidence):
    manifest, entries = evidence
    _, path = entries[0]
    path.write_bytes(path.read_bytes()[:-12])  # remove IEND
    result = check_evidence(manifest, entries)
    assert result["verdict"] == "FAIL"
    assert result["frames_checked"] == 2
    assert [error["path"] for error in result["read_errors"]] == ["control"]
