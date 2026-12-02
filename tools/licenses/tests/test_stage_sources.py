import pytest

from stage_sources import INDEX, MANIFESTS, PLANS, ROOT, STAGES, read_csv, read_json, render_index, stage_sources
from test_attributions import LICENSES_MD, visible_text


PRODUCT_NOTICES = {
    "NMT": "numeryczny model terenu (NMT)",
    "NMPT": "Numeryczny model pokrycia terenu (NMPT)",
    "ORTO": "ortofotomapa",
    "BDOT10k": "BDOT10k",
    "Budynki3D LoD1": "LoD1 (2024)",
    "Budynki3D LoD2": "LoD2 (2017)",
    "PRG": "Państwowy Rejestr Granic (PRG)",
}


def test_stage_manifests_have_registered_and_visible_attributions():
    sources = stage_sources()
    assert INDEX.read_text(encoding="utf-8") == render_index(sources)
    assert f"({INDEX.name})" in LICENSES_MD.read_text(encoding="utf-8")

    text = visible_text()
    osm = text.split("\nOpenStreetMap\n", 1)[1].split("\nGłówny Urząd", 1)[0]
    gugik = text.split("\nGłówny Urząd Geodezji i Kartografii\n", 1)[1].split("\nBank Danych", 1)[0]
    for source in sources:
        manifest = read_json(MANIFESTS / f"{source}.json")
        # The in-game text derives the licence and product notice from the
        # manifest, with punctuation adapted for shared provider paragraphs.
        credit = manifest["attribution"].replace(", CC BY 4.0", "")
        if source == "osm-geofabrik-podlaskie":
            assert credit in osm and manifest["license"] in osm, source
        else:
            assert credit in gugik and PRODUCT_NOTICES[manifest["product"]] in gugik, source
            if manifest["product"].startswith("Budynki3D"):
                assert "CC BY 4.0" in manifest["license"] and "CC BY 4.0" in gugik, source


@pytest.mark.parametrize("stage", STAGES)
def test_stage_cache_pins_files_from_the_attributed_manifests(stage):
    manifests = {}
    for row in read_csv(PLANS / f"d67-etap{stage}" / "cache.csv"):
        source = row["manifest"]
        if source not in manifests:
            manifest = read_json(MANIFESTS / f"{source}.json")
            manifests[source] = {(entry["local_path"], entry["sha256"]) for entry in manifest["files"]}
        assert (row["local_path"], row["sha256"]) in manifests[source], (source, row["local_path"])


def test_cc0_manifest_has_registered_attributions_and_current_screen_text():
    manifest = read_json(ROOT / "art-source/world/cc0/cc0_manifest.json")
    registry = LICENSES_MD.read_text(encoding="utf-8")
    for asset in manifest["assets"]:
        register_rows = [line for line in registry.splitlines() if line.startswith(f'| `{asset["id"]}` |')]
        assert any(asset["page"] in line and asset["license"] in line for line in register_rows), asset["id"]

    text = visible_text()
    draft = (ROOT / "docs/owner/ATTRIBUTION-SCREEN-DRAFT.md").read_text(encoding="utf-8")
    assets = {asset["id"]: asset for asset in manifest["assets"]}
    for asset_id in ("cobblestone_03", "cobblestone_floor_08"):
        asset = assets[asset_id]
        assert asset["name"] in text and asset["name"] in draft
        assert all(author in text for author in asset["authors"])
    assert ("ambientCG" in text) == any(asset["source"] == "ambientcg" for asset in assets.values())
