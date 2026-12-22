"""Testy regresyjne dla 3 ustaleń Groka (artifacts/grok-zw-20-s25/USTALENIA.tsv) + filtra NMPT."""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
for extra in (
    REPO,
    REPO / "tools" / "worldgen",
    REPO / "tools" / "worldgen" / "ktl",
    Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25\deps"),
):
    if extra.is_dir() and str(extra) not in sys.path:
        sys.path.insert(0, str(extra))

import ingest
import regions
from ktl import export_batch as batch
from ktl import grid


def _row(godlo: str, date: str, x0: float):
    return {
        "godlo": godlo,
        "akt_data": date,
        "akt_rok": date[:4],
        "char_przestrz": "1.00 m",
        "format": "ARC/INFO ASCII GRID",
        "uklad_h": "PL-EVRF2007-NH",
        "url_do_pobrania": f"u/{godlo}-{date}",
        "ring": [[x0, 0], [x0 + 1, 0], [x0 + 1, 1], [x0, 1], [x0, 0]],
    }


def test_ingest_unpinned_joins_flight_days_of_latest_year():
    rows = [
        _row("a", "2024-05-27", 0),
        _row("b", "2024-05-27", 1),
        _row("a", "2025-05-25", 0),
        _row("b", "2025-05-27", 1),
    ]
    bbox = (0, 0, 2, 1)
    # Default key="akt_data" kept for backwards compatibility (ADR 0212 test).
    old = ingest.pick_latest(rows, bbox, lambda r: True)
    assert {r["akt_rok"] for r in old} == {"2024"}
    # Explicit key="akt_rok" joins flight days of 2025 instead of falling back to 2024.
    got = ingest.pick_latest(rows, bbox, lambda r: True, key="akt_rok")
    assert {r["akt_rok"] for r in got} == {"2025"}
    assert {r["godlo"] for r in got} == {"a", "b"}


def test_ingest_effective_nmt_pin_preserves_existing_manifest_year(tmp_path, monkeypatch):
    monkeypatch.setattr(ingest, "MANIFEST_DIR", tmp_path)
    monkeypatch.setattr(regions, "source_pins", lambda rid: {})
    assert ingest.effective_nmt_pin("nowy-region") is None
    (tmp_path / "gugik-nmt-2024-s8-03.json").write_text("{}", encoding="utf-8")
    assert ingest.effective_nmt_pin("s8-03") == "2024"
    # Authored pin takes priority over manifest year.
    monkeypatch.setattr(regions, "source_pins", lambda rid: {"nmt_year": "2022"})
    assert ingest.effective_nmt_pin("s8-03") == "2022"
    # Multiple manifest years without authored pin -> None (let caller use latest year).
    monkeypatch.setattr(regions, "source_pins", lambda rid: {})
    (tmp_path / "gugik-nmt-2025-s8-03.json").write_text("{}", encoding="utf-8")
    assert ingest.effective_nmt_pin("s8-03") is None


@pytest.mark.parametrize("rid,expected_pin", [
    ("s8-03", "2024"),
    ("knyszyn", "2022"),
    ("knyszyn-s", "2022"),
    ("bialystok-knyszynska", "2022"),
])
def test_real_four_unpinned_regions_keep_manifest_year_and_have_2025_when_unpinned(rid, expected_pin):
    af = ingest.availability_path(rid)
    if not af.exists():
        pytest.skip(f"{af} missing")
    assert ingest.effective_nmt_pin(rid) == expected_pin
    idx = json.loads(af.read_text(encoding="utf-8"))
    bb = regions.get(rid).bbox
    pred = lambda r: (
        r.get("char_przestrz") == "1.00 m"
        and r.get("format", "").startswith("ARC/INFO")
        and r.get("uklad_h") == "PL-EVRF2007-NH"
    )
    unpinned = ingest.pick_latest(idx["products"]["NMT"], bb, pred, key="akt_rok")
    assert unpinned and unpinned[0]["akt_rok"] == "2025"
    pinned = ingest.pick_latest(
        idx["products"]["NMT"], bb, lambda r: pred(r) and r.get("akt_rok") == expected_pin, key="akt_rok"
    )
    assert pinned and pinned[0]["akt_rok"] == expected_pin


def test_needed_sheets_includes_edge_only_sheet_podlaskie_055_112():
    bb = grid.bbox_of("podlaskie-055-112")
    got = batch.needed_sheets(bb)
    assert {
        "N-34-92-D-a-3-4",
        "N-34-92-D-a-4-3",
        "N-34-92-D-c-1-2",
        "N-34-92-D-c-2-1",
    }.issubset(got)


def test_needed_sheets_covers_all_extra_json_tiles():
    extra_path = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-etap3-dane-s25\extra.json")
    if not extra_path.exists():
        pytest.skip("extra.json missing")
    extra = json.loads(extra_path.read_text(encoding="utf-8"))
    for tile, sheets in extra.items():
        got = batch.needed_sheets(grid.bbox_of(tile))
        missing = set(sheets) - got
        assert not missing, f"{tile}: missing {sorted(missing)}"


def test_nmt_index_prefers_latest_year_excludes_nmpt_and_rejects_conflict(tmp_path, monkeypatch):
    gugik = tmp_path / "gugik"
    d_nmpt = gugik / "gugik-nmpt-2025-sample"
    d_2022 = gugik / "gugik-nmt-2022-old"
    d_2025 = gugik / "gugik-nmt-2025-new"
    d_2025_dup = gugik / "gugik-nmt-2025-dup"
    for d in (d_nmpt, d_2022, d_2025, d_2025_dup):
        d.mkdir(parents=True)
    (d_nmpt / "82544_1_N-34-107-C-a-1-4.asc").write_bytes(b"NMPT")
    (d_2022 / "76753_1_N-34-107-C-a-1-4.asc").write_bytes(b"OLD2022")
    (d_2025 / "83184_2_N-34-107-C-a-1-4.asc").write_bytes(b"NEW2025")
    (d_2025_dup / "83184_2_N-34-107-C-a-1-4.asc").write_bytes(b"NEW2025")

    monkeypatch.setattr(batch, "RAW_GUGIK", gugik)
    monkeypatch.setattr(batch, "EXTRA_NMT_ROOTS", ())
    monkeypatch.setattr(batch, "_NMT", None)

    idx = batch.nmt_index()
    assert idx["N-34-107-C-a-1-4"].parent.name in ("gugik-nmt-2025-new", "gugik-nmt-2025-dup")
    assert "nmpt" not in str(idx["N-34-107-C-a-1-4"]).lower()

    # Explicit preferred_year keeps the pinned survey year.
    pinned = batch.nmt_index(preferred_year=2022)
    assert pinned["N-34-107-C-a-1-4"].parent.name == "gugik-nmt-2022-old"

    # Conflicting files (different size) inside the winning year must raise ValueError.
    (d_2025_dup / "83184_2_N-34-107-C-a-1-4.asc").write_bytes(b"DIFFERENT_2025")
    monkeypatch.setattr(batch, "_NMT", None)
    with pytest.raises(ValueError, match="Conflicting NMT files"):
        batch.nmt_index()

    # Same size, different prefix/content inside the winning year must also raise ValueError.
    (d_2025_dup / "83184_2_N-34-107-C-a-1-4.asc").unlink()
    (d_2025_dup / "83184_9_N-34-107-C-a-1-4.asc").write_bytes(b"OTH2025")
    monkeypatch.setattr(batch, "_NMT", None)
    with pytest.raises(ValueError, match="Conflicting NMT files"):
        batch.nmt_index()


def test_real_nmt_index_picks_2025_and_excludes_nmpt():
    if not batch.RAW_GUGIK.is_dir():
        pytest.skip("Data/raw/gugik missing")
    saved_cache = batch._NMT
    batch._NMT = None
    try:
        idx = batch.nmt_index()
    finally:
        batch._NMT = saved_cache
    for godlo in ("N-34-107-C-a-1-4", "N-34-107-A-c-3-4"):
        assert "2025" in idx[godlo].parent.name, (godlo, idx[godlo])
    assert not [g for g, p in idx.items() if "nmpt" in p.parent.name.lower()]
