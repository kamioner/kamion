"""pytest setup for GIS pipeline tests.

Run from repo root:
    uv run --project tools/worldgen pytest tests/gis -q

Tests that need raw data (Data/raw/, gitignored) are skipped when it is missing; run
`tools/worldgen/ingest.py --region bialystok-industrial-c` first to enable them.
"""

from __future__ import annotations

import json
import sys
from contextlib import contextmanager
from copy import deepcopy
from functools import lru_cache
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))

REGION_ID = "bialystok-industrial-c"
REGION_DIR = REPO / "Data" / "Regions" / REGION_ID


# Build 12 predates the EC refuge fix. Retire each independent S25 golden
# automatically as soon as the corresponding production file is republished.
_BUILD12 = {
    "fidelity_qa.json": "b93b8c1469239f2a4b198affe3d57f6838d720eb0be9813e087b613b0f58ae7f",
    "road_consistency_qa.json": "051951c453d1ce5d842c033ccf9f71dc7ddaee7cbb382922f4722fd53ef001b8",
    "world_manifest.json": "4ef317f4cdde43090d0e279122fb16aabbb563ab71ad6cae29312fbcbb938685"
}


def road_reference(path):
    import hashlib
    if path.exists() and hashlib.sha256(path.read_bytes().replace(b"\r\n", b"\n")).hexdigest() == _BUILD12[path.name]:
        return Path(__file__).with_name("reference") / path.name
    return path


def _file_version(path):
    try:
        stat = path.stat()
    except FileNotFoundError:
        return None
    return stat.st_ino, stat.st_size, stat.st_mtime_ns, stat.st_ctime_ns


@pytest.fixture(scope="session")
def read_generated_json():
    """Share read-only manifests and QA reports among tests that opt in."""
    @lru_cache(maxsize=16)
    def read(path, version):
        return json.loads(path.read_text(encoding="utf-8"))

    def current(path):
        return read(path, _file_version(path))

    return current


@pytest.fixture(scope="session")
def reuse_nominal_seams():
    """Reuse nominal seam inputs within explicit road-stage integration checks."""
    from roads import pipeline, seam_taper, standards

    original = seam_taper.region_nominal_sides
    inputs = ("region.yaml", "roads.graph.json", "overrides.yaml", "generated/osm_context.json",
              "generated/streetscape_sources.json", *pipeline.GENERATED_OVERRIDES)

    @lru_cache(maxsize=64)
    def compute(region_id, root, lane_widening, versions):
        return original(region_id, root)

    def nominal_sides(region_id, regions=None):
        root = regions or seam_taper.REGIONS
        versions = tuple(_file_version(root / region_id / name) for name in inputs)
        return deepcopy(compute(region_id, root, standards.GAMEPLAY_LANE_WIDEN_M, versions))

    @contextmanager
    def reuse():
        with pytest.MonkeyPatch.context() as patch:
            patch.setattr(seam_taper, "region_nominal_sides", nominal_sides)
            yield

    return reuse


@pytest.fixture(scope="session")
def region():
    import regions
    return regions.get(REGION_ID)


@pytest.fixture(scope="session")
def graph():
    p = REGION_DIR / "roads.graph.json"
    if not p.exists():
        pytest.skip("roads.graph.json not built")
    return json.loads(p.read_text(encoding="utf-8"))


@pytest.fixture(scope="session")
def buildings_fc():
    p = REGION_DIR / "buildings.geojson"
    if not p.exists():
        pytest.skip("buildings.geojson not built")
    return json.loads(p.read_text(encoding="utf-8"))


@pytest.fixture(scope="session")
def measured_cross_sections():
    """Provide measured geometry during explicit session fixture setup."""
    from roads import standards as S

    @contextmanager
    def measured():
        with pytest.MonkeyPatch.context() as patch:
            patch.setattr(S, "GAMEPLAY_LANE_WIDEN_M", 0.0)
            yield

    return measured


@pytest.fixture(scope="session")
def piers_check(reuse_nominal_seams, measured_cross_sections):
    """(report, world) of tools/worldgen/qa/check_piers_vs_roads.py for the default region: the road stage of the
    generator on a flat ground model. No Data/raw, no Unity; about 100 s, once per session (ADR 0198 / 0226)."""
    sys.path.insert(0, str(REPO / "tools" / "worldgen" / "qa"))
    import check_piers_vs_roads as K
    with measured_cross_sections(), reuse_nominal_seams():
        return K.check(REGION_ID)


def raw_available() -> bool:
    import sources
    for ds in ("gugik-nmt-2025-" + REGION_ID, "gugik-bdot10k-2061", "gugik-lod1-2024-2061", "gugik-lod2-2017-2061",
               "osm-geofabrik-podlaskie"):
        m = sources.load_manifest(ds)
        if not m:
            return False
        files = m.get("files") or [{"local_path": m.get("local_path")}]
        if not all((REPO / f["local_path"]).exists() for f in files):
            return False
    return True


needs_raw = pytest.mark.skipif(not raw_available(), reason="raw data not ingested (Data/raw is gitignored)")


LFS_POINTER_MAGIC = b"version https://git-lfs.github.com/spec/v1"


def is_lfs_pointer(path) -> bool:
    """True when a tracked binary file is only a git-lfs pointer (CI checks out with lfs: false)."""
    try:
        with Path(path).open("rb") as fh:
            return fh.read(len(LFS_POINTER_MAGIC)) == LFS_POINTER_MAGIC
    except OSError:
        return False


def _lfs_required(path) -> bool:
    """True when `path` matches KAMION_LFS_REQUIRED (comma-separated repo-relative globs, the same list CI gives to
    `git lfs pull --include`). There a pointer means the pull failed or the list is out of date: fail, do not skip."""
    import fnmatch
    import os
    globs = [g.strip() for g in os.environ.get("KAMION_LFS_REQUIRED", "").split(",") if g.strip()]
    try:
        rel = Path(path).resolve().relative_to(REPO).as_posix()
    except ValueError:
        return False
    return any(fnmatch.fnmatch(rel, g) for g in globs)


def require_lfs(*paths) -> None:
    """Skip the test when any given file is a git-lfs pointer instead of the real binary.

    CI checks out with lfs: false (LFS transfer budget) and then pulls only the ~18 MB the gis tests read
    (`.github/workflows/ci.yml`, job gis, LFS_GIS); everything else stays a pointer there and tests reading it
    skip. For paths in KAMION_LFS_REQUIRED a pointer is a failure. Locally, with LFS pulled, tests run unchanged.
    """
    for path in paths:
        if is_lfs_pointer(path):
            if _lfs_required(path):
                pytest.fail(f"plik LFS miał być pobrany w CI (KAMION_LFS_REQUIRED), a jest wskaźnikiem: {path}")
            pytest.skip(f"plik LFS niepobrany (wskaźnik): {path} - run `git lfs pull --include <path>`")


def pytest_configure(config):
    config.addinivalue_line("markers", "generated_world: use generator gameplay cross-sections (D94)")
    config.addinivalue_line(
        "markers",
        "unit: fast pure-function unit tests on small synthetic data; run in CI without Data/raw "
        "(`pytest tests/gis -m unit`)",
    )


@pytest.fixture
def measured_widths(monkeypatch):
    """D94 / ADR 0306: the network with the MEASURED cross-sections (GAMEPLAY_LANE_WIDEN_M = 0) for tests that compare
    the generator with the orthophoto / BDOT / authored measurements."""
    import sys as _sys
    from pathlib import Path as _P
    _sys.path.insert(0, str(_P(__file__).resolve().parents[2] / "tools" / "worldgen"))
    from roads import standards as _S
    monkeypatch.setattr(_S, "GAMEPLAY_LANE_WIDEN_M", 0.0)



@pytest.fixture(scope="module", autouse=True)
def gis_cross_sections(request):
    """Measured geometry by default; generated_world modules use the generator's D94.

    Module scope includes module fixtures, unlike a function monkeypatch. Restore
    the value afterwards so test order cannot change route/link generation.
    """
    from roads import standards as S
    value = S.GAMEPLAY_LANE_WIDEN_M
    S.GAMEPLAY_LANE_WIDEN_M = (
        S.GAMEPLAY_LANE_WIDEN_DEFAULT_M
        if request.node.get_closest_marker("generated_world") else 0.0
    )
    try:
        yield
    finally:
        S.GAMEPLAY_LANE_WIDEN_M = value


@pytest.fixture(scope="session")
def sheet_manifests():
    """Only indexed sheets prove plan coverage. Validate the separate KTL raster schema too."""
    inventories = []
    for pattern in ("gugik-nmt-*.json", "gugik-orto-*-rgb-0p25-*.json"):
        for path in (REPO / "Data/SourceManifests").glob(pattern):
            manifest = json.loads(path.read_text(encoding="utf8"))
            if path.stem in {"gugik-nmt-ktl-s25", "gugik-nmt-ktl-xyz-s25"}:
                assert manifest["id"] == path.stem and manifest["product"] == "NMT"
                assert manifest["files"]
                for entry in manifest["files"]:
                    assert entry["size_bytes"] > 0 and len(entry["sha256"]) == 64
                    assert "godlo" not in entry and "local_path" in entry
            else:
                inventories.append(manifest)
    return inventories
