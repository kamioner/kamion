"""Q10Fix B-09. Run before and after the acceptance import."""
from pathlib import Path
import re
import subprocess


def test_q10fix_asset_pairs():
    root = Path(__file__).resolve().parents[2]
    base = "game/Assets/_Project/World/Runtime/"
    names = "BuildingJobs ContactStrip JunctionJobs KtlProvider PointRenderer RoadJobs TerrainJobs TileSaveMap TileScheduler"
    sources = [base + "Procedural/" + name + ".cs" for name in names.split()]
    sources.append(base + "Streaming/KtlReader.cs")
    metas = [name + ".meta" for name in sources]

    def git(*args):
        return subprocess.check_output(["git", *args], cwd=root, text=True).splitlines()

    tracked = set(git("ls-files", "--", *sources, *metas))
    missing = sorted(set(sources + metas) - tracked)
    assert not missing, missing
    assert not git("diff", "--name-only", "--", *metas)
    owners = {}
    for path in (root / "game/Assets").rglob("*.meta"):
        match = re.search(rb"^guid: ([0-9a-fA-F]{32})\s*$", path.read_bytes(), re.M)
        if match:
            owners.setdefault(match[1].lower(), []).append(path.relative_to(root).as_posix())
    for name in metas:
        matches = [paths for paths in owners.values() if name in paths]
        assert matches == [[name]], (name, matches)
