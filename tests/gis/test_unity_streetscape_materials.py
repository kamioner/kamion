import json
from pathlib import Path

from streetscape.materials import M


def test_unity_streetscape_catalog_matches_generator():
    repo = Path(__file__).resolve().parents[2]
    catalog_path = repo / "art-source/world/materials/streetscape_materials.json"
    catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
    missing = sorted(M.keys() - catalog.keys())
    obsolete = sorted(catalog.keys() - M.keys())
    changed = sorted(name for name in M.keys() & catalog.keys() if M[name] != catalog[name])

    assert not (missing or obsolete or changed), (
        f"Unity streetscape catalog: missing={missing}, obsolete={obsolete}, changed={changed}. "
        "Run tools/worldgen/streetscape/export_unity_materials.py with the worldgen interpreter."
    )
