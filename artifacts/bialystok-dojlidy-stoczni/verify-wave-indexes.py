"""Replay wave_inputs in a private scratch tree, checking the supplied indexes."""
import json
import os
from pathlib import Path
import shutil
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from wave_inputs import regional_inputs, rows

PLAN = EVIDENCE / "wejscia"
RID = "bialystok-dojlidy-stoczni"
REL = Path("Data/SourceManifests")
PRODUCTS = {p["manifest"] for p in rows(PLAN / "cache.csv")}
PACKAGES = {f"gugik-{p['paczka']}-{p['teryt']}" for p in rows(PLAN / "paczki-powiatowe.csv")}
INDEXES = [f"wave-offline-nmt-{RID}", f"wave-offline-orto-{RID}", f"{RID}.gugik-availability"]


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


with tempfile.TemporaryDirectory(prefix=".index-check-", dir=EVIDENCE) as tmp:
    scratch = Path(tmp).resolve()
    assert scratch.parent == EVIDENCE
    (scratch / REL).mkdir(parents=True)
    for identifier in sorted(PRODUCTS | PACKAGES):
        filename = identifier + ".json"
        source = (PLAN / "catalog" if identifier in PRODUCTS else ROOT / REL) / filename
        shutil.copyfile(source, scratch / REL / filename)
        files = read(source)["files"]
        if identifier in PRODUCTS:
            allowed = {row["local_path"] for row in rows(PLAN / "cache.csv") if row["manifest"] == identifier}
            files = [record for record in files if record["local_path"] in allowed]
        for record in files:
            relative = Path(record["local_path"])
            assert relative.parts[:2] == ("Data", "raw") and ".." not in relative.parts
            destination = scratch / relative
            destination.parent.mkdir(parents=True, exist_ok=True)
            os.link(ROOT / relative, destination)
    regional_inputs(scratch, PLAN, write=True, tiles=(RID,))
    for identifier in INDEXES:
        filename = identifier + ".json"
        assert read(scratch / REL / filename) == read(ROOT / REL / filename), filename
        print(f"OK {filename}")
