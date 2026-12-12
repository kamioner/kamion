"""Próba sync_city na kopii manifestu i atrapach scen jak w test_bialystok_full."""
import json
import runpy
import tempfile
from pathlib import Path

here = Path(__file__).resolve().parent
root = here.parents[1]
sync = runpy.run_path(str(root / "scripts/export-region-catalog.py"))["sync_city"]
rid = "bialystok-bagnowka"
source = root / "Data/Regions/bialystok-bojary/generated/world_manifest.json"
data = json.loads(source.read_text(encoding="utf-8"))
assert data["region"] != rid
with tempfile.TemporaryDirectory(dir=here) as folder:
    base = Path(folder)
    sync.__globals__.update(REGIONS=base, SCENES=base)
    path = base / rid / "generated/world_manifest.json"
    path.parent.mkdir(parents=True)
    for suffix in ("", "_Tile"):
        (base / rid / f"World_{rid}{suffix}.unity").write_text("{}", encoding="utf-8")
    for case, payload in [
        ("zgodny", json.dumps(dict(data, region=rid))),
        ("obcy", source.read_text(encoding="utf-8")),
        ("bez region", "{}"), ("urwany", "{"), ("pusty", "")
    ]:
        path.write_text(payload, encoding="utf-8")
        variant = dict(regions=[], candidates=[rid])
        cat = dict(regions=[])
        try:
            sync(cat, variant, [rid])
            result = "przyjeto"
        except SystemExit as exc:
            result = str(exc)
        print(case, result, len(cat["regions"]), len(variant["regions"]), len(variant["candidates"]))
