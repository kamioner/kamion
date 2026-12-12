"""B-198: audit before regional_inputs chooses the last sheet's metadata."""
import json
import subprocess
import sys
from pathlib import Path

import pytest

CLI = Path(__file__).resolve().parents[2] / "tools/worldgen/qa/check_sheet_metadata.py"
META = dict(license="L", attribution="A", provider="P", product="NMT")


def run(root, sheets):
    directory = root / "Data/SourceManifests"
    directory.mkdir(parents=True, exist_ok=True)
    (root / "queue.csv").write_text("tile\nwest\n", encoding="utf8")
    cache = ["godlo,manifest"]
    rows = ["region,produkt,godło_1_5000,status"]
    for tile, product, code, metadata in sheets:
        name = f"gugik-{product.lower()}-{code}"
        (directory / f"{name}.json").write_text(json.dumps(metadata), encoding="utf8")
        cache.append(f"{code},{name}")
        rows.append(f"{tile},{product},{code},LOKALNIE")
    for filename, lines in [("cache.csv", cache), ("arkusze.csv", rows)]:
        (root / filename).write_text("\n".join(lines), encoding="utf-8-sig")
    return subprocess.run([sys.executable, CLI, root, "--root", root],
                          capture_output=True, text=True, check=False)


@pytest.mark.parametrize("field", META)
@pytest.mark.parametrize("value", ["different", None, "  "])
def test_conflict(tmp_path, field, value):
    changed = META.copy()
    if value is None:
        del changed[field]
    else:
        changed[field] = value
    pair = [("west", "NMT", "A1", META), ("west", "NMT", "B2", changed)]
    first = run(tmp_path, pair)
    second = run(tmp_path, pair[::-1])
    assert first.returncode == second.returncode == 1
    assert first.stderr == second.stderr
    for token in (field, "wave-offline-nmt-west", "gugik-nmt-A1", "gugik-nmt-B2"):
        assert token in first.stderr


def test_separate_indexes(tmp_path):
    result = run(tmp_path, [("west", "NMT", "A1", META), ("west", "NMT", "B2", META),
                            ("west", "ORTO", "A1", dict(META, product="ORTO")),
                            ("east", "NMT", "C3", dict(META, provider="other"))])
    assert result.returncode == 0, result.stderr
