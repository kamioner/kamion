"""M31: license audit tests (CLAUDE.md rule 8).

- no tracked asset comes from Fab/Megascans/Quixel (names, paths, model metadata)
- no tracked file names/paths indicate Google Maps/Street View/Earth/3D Tiles
- every git-tracked asset is covered by an entry (path or pattern) in docs/LICENSES.md;
  assets with only an UNVERIFIED-section entry are reported as xfail with the count
"""

from __future__ import annotations

import json
from pathlib import Path
import subprocess
import sys

import pytest

import audit as A

REPO = A.REPO


def test_generated_paths_excluded_from_assets():
    """Reguła: ścieżki z segmentem `generated`/`_Generated` to wyniki kodu i nie są audytowane."""
    assets = A.list_assets()
    assert assets, "asset list must not be empty"
    assert not [a.path for a in assets if A.is_code_generated(a.path)]
    tracked = A.tracked_files()
    generated_tracked = [p for p in tracked if A.is_code_generated(p) and A.category_of(p)]
    assert generated_tracked, "expected some code-generated tracked assets to exist (sanity check)"
    assert not [p for p in generated_tracked if p in {a.path for a in assets}]


def test_no_fab_megascans_quixel_in_tracked_asset_names():
    assets = A.list_assets()
    hits = []
    for a in assets:
        for tok in A.FAB_NAME_TOKENS:
            if tok.search(a.path):
                hits.append((a.path, tok.pattern))
    assert not hits, f"Fab/Megascans/Quixel w nazwach/ścieżkach zasobów: {hits}"


def test_no_fab_megascans_quixel_in_model_metadata():
    """GLB/FBX mogą zawierać nazwę producenta w nagłówku JSON — skan treści (LFS pointer = skip)."""
    hits = []
    for a in A.list_assets():
        if Path(a.path).suffix.lower() not in {".glb", ".fbx", ".obj"}:
            continue
        p = REPO / a.path
        if not p.is_file() or A._is_lfs_pointer(p):
            continue
        blob = p.read_bytes().lower()
        for tok in A.FAB_CONTENT_TOKENS:
            if tok in blob:
                hits.append((a.path, tok.decode()))
    assert not hits, f"Fab/Megascans/Quixel w metadanych modeli: {hits}"


def test_no_google_sources_in_tracked_paths():
    # ADR 0002 to sam zakaz źródeł Google — jego nazwa zawiera „google”, ale to nie zasób Google.
    allow = {"docs/adr/0002-data-sources-no-google.md"}
    hits = []
    for p in A.tracked_files():
        if p in allow:
            continue
        for tok in A.GOOGLE_NAME_TOKENS:
            if tok.search(p):
                hits.append((p, tok.pattern))
    assert not hits, f"ścieżki wskazujące na źródła Google: {hits}"


def test_no_google_in_model_metadata():
    hits = []
    for a in A.list_assets():
        if Path(a.path).suffix.lower() not in {".glb", ".fbx", ".obj"}:
            continue
        p = REPO / a.path
        if not p.is_file() or A._is_lfs_pointer(p):
            continue
        blob = p.read_bytes().lower()
        for tok in A.GOOGLE_CONTENT_TOKENS:
            if tok in blob:
                hits.append((a.path, tok.decode()))
    assert not hits, f"Google w metadanych modeli: {hits}"


def test_all_tracked_assets_covered_in_licenses_md():
    rep = A.audit()
    assert not rep["suspicious"], f"podejrzane zasoby: {rep['suspicious']}"
    # Integracja r5: dziś 0 niepokrytych (2383/2383), więc twardy fail zamiast xfail - nowy zasób bez wpisu
    # w docs/LICENSES.md (albo tylko z wpisem w sekcji UNVERIFIED) ma zatrzymać testy, a nie zniknąć w xfail.
    assert not rep["unverified"], (f"{len(rep['unverified'])} śledzonych zasobów bez potwierdzonego wpisu w "
                                   f"docs/LICENSES.md: {rep['unverified'][:20]}")
    assert rep["covered"], "asset list must not be empty"


def test_pattern_matching_braces_dir_suffix():
    assert A.pattern_matches("art-source/world/vegetation/{leaves,bark}_*.png", "art-source/world/vegetation/leaves_pine.png")
    assert A.pattern_matches("art-source/world/vegetation/{leaves,bark}_*.png", "art-source/world/vegetation/bark_birch.png")
    assert not A.pattern_matches("art-source/world/vegetation/{leaves,bark}_*.png", "art-source/world/vegetation/grass_tuft.png")
    assert A.pattern_matches("art-source/world/materials/_renders/", "art-source/world/materials/_renders/tiling_asphalt_worn.jpg")
    assert A.pattern_matches("Environment/DrivingLab/Textures/T_*.png", "game/Assets/_Project/Environment/DrivingLab/Textures/T_Asphalt.png")
    assert A.pattern_matches("T_ClearClouds.png", "game/Assets/_Project/Rendering/Resources/Sky/T_ClearClouds.png")
    assert not A.pattern_matches("docs/reports/map/*.png", "docs/reports/visual/world-c/x.png")


@pytest.mark.parametrize("extension", [".flac", ".FLAC"])
def test_audit_flac_with_basename_entry(tmp_path, monkeypatch, extension):
    name = f"engine{extension}"
    asset = f"artifacts/listening/{name}"
    generated = f"game/Assets/_Generated/Audio/{name}"
    licenses = tmp_path / "LICENSES.md"
    monkeypatch.setattr(A, "LICENSES", licenses)
    monkeypatch.setattr(A, "tracked_files", lambda: [asset, generated])

    licenses.write_text(f"# Licencje\n\n| `{name}` | własna synteza |\n", encoding="utf-8")
    report = A.audit()
    assert report["total"] == 1
    assert report["by_category"] == {"audio": 1}
    assert report["covered"] == [asset]
    assert report["assets"][0]["covered_by"] == [name]

    licenses.write_text("# Licencje\n", encoding="utf-8")
    report = A.audit()
    assert report["total"] == 1
    assert report["unverified"] == [asset]


@pytest.mark.parametrize(("pattern", "path"), [
    ("game/Assets/T_Sky.png", "game/Assets/T_Sky.png"),
    ("game/Assets/T_*.png", "game/Assets/T_Sky.png"),
    ("game/Assets/", "game/Assets/T_Sky.png"),
    ("{game,research}/Assets/T_Sky.png", "game/Assets/T_Sky.png"),
    ("{game,research}/Assets/T_Sky.png", "research/Assets/T_Sky.png"),
])
def test_repo_root_patterns_do_not_match_nested_copies(pattern, path):
    assert A.pattern_matches(pattern, path)
    assert not A.pattern_matches(pattern, f"docs/fixture/{path}")


def test_audit_json_reports_unverified_nested_copy(tmp_path, monkeypatch):
    approved = "game/Assets/_Project/Rendering/Resources/Sky/T_ClearClouds.png"
    unrelated = f"research/atrapa/{approved}"
    subprocess.run(["git", "init", "-q"], cwd=tmp_path, check=True)
    for path in (approved, unrelated):
        source = tmp_path / path
        source.parent.mkdir(parents=True)
        source.touch()
    subprocess.run(["git", "add", "--", approved, unrelated], cwd=tmp_path, check=True)

    licenses = tmp_path / "LICENSES.md"
    licenses.write_text(f"# Licencje\n\n| `{approved}` | test |\n", encoding="utf-8")
    report = tmp_path / "report.json"
    monkeypatch.setattr(A, "REPO", tmp_path)
    monkeypatch.setattr(A, "LICENSES", licenses)
    monkeypatch.setattr(sys, "argv", ["audit.py", "--json", str(report)])

    assert A.main() == 0
    result = json.loads(report.read_text(encoding="utf-8"))
    assert result["total"] == 2
    assert result["covered"] == [approved]
    assert result["unverified"] == [unrelated]


@pytest.mark.parametrize(("registry", "status", "pending"), [
    pytest.param("## Reviewed\n`{asset}`\n", "covered", False, id="visible"),
    pytest.param("## Reviewed\n", "unverified", False, id="removed"),
    pytest.param("## Reviewed\n<!-- `{asset}` -->\n", "unverified", False, id="inline-entry"),
    pytest.param("## Reviewed\n<!--\n| `{asset}` | own |\n-->\n",
                 "unverified", False, id="multiline-entry"),
    pytest.param("## UNVERIFIED\n<!--\n## Reviewed\n-->\n`{asset}`\n",
                 "unverified", True, id="hidden-heading"),
    pytest.param("## UNVERIFIED\n<!-- ## Reviewed -->\n`{asset}`\n",
                 "unverified", True, id="inline-hidden-heading"),
    pytest.param("## Reviewed <!-- UNVERIFIED -->\n`{asset}`\n",
                 "covered", False, id="hidden-heading-marker"),
    pytest.param("## Reviewed\n<!-- `other.png` --> | `{asset}` | own | <!-- note -->\n",
                 "covered", False, id="visible-adjacent"),
    pytest.param("## Reviewed\n<!--\n| `{asset}` | own |\n",
                 "unverified", False, id="unclosed-comment"),
])
def test_audit_json_ignores_html_comments(tmp_path, monkeypatch, registry, status, pending):
    asset = "fixture.png"
    subprocess.run(["git", "init", "-q"], cwd=tmp_path, check=True)
    (tmp_path / asset).touch()
    subprocess.run(["git", "add", "--", asset], cwd=tmp_path, check=True)

    licenses = tmp_path / "LICENSES.md"
    licenses.write_text(registry.format(asset=asset), encoding="utf-8")
    report = tmp_path / "report.json"
    monkeypatch.setattr(A, "REPO", tmp_path)
    monkeypatch.setattr(A, "LICENSES", licenses)
    monkeypatch.setattr(sys, "argv", ["audit.py", "--json", str(report)])

    assert A.main() == 0
    result = json.loads(report.read_text(encoding="utf-8"))
    assert result["total"] == 1
    assert result["covered"] == ([asset] if status == "covered" else [])
    assert result["unverified"] == ([asset] if status == "unverified" else [])
    assert result["suspicious"] == []
    assert result["assets"][0]["unverified_by"] == ([asset] if pending else [])


@pytest.mark.parametrize(("body", "covered", "pending"), [
    pytest.param("```markdown\n`{asset}`\n```\n", False, False, id="backticks"),
    pytest.param("~~~markdown\n`{asset}`\n~~~\n", False, False, id="tildes"),
    pytest.param("## UNVERIFIED\n```md\n## Zasoby\n```\n`{asset}`\n",
                 False, True, id="heading-inside"),
    pytest.param("## UNVERIFIED\n```md\n## Przykład\n```\n## Zasoby\n`{asset}`\n",
                 True, False, id="heading-outside"),
    pytest.param("   ````md\n```\n`{asset}`\n  ````` \t\n", False, False, id="shorter-close"),
    pytest.param("````\n`````\n`{asset}`\n", True, False, id="longer-close"),
    pytest.param("~~~~\n````\n~~~~ tekst\n`{asset}`\n~~~~\n", False, False, id="invalid-close"),
    pytest.param("~~~\n## Zasoby\n`{asset}`", False, False, id="unclosed"),
    pytest.param("```html\n<!--\n```\n`{asset}`\n", True, False, id="comment-in-fence"),
    pytest.param("<!--\n```\n-->\n`{asset}`\n", True, False, id="fence-in-comment"),
    pytest.param("``` tekst `kod`\n`{asset}`\n", True, False, id="invalid-backtick-info"),
    pytest.param("~~~ tekst `{asset}`\n~~~\n", False, False, id="tilde-info"),
])
def test_audit_json_ignores_fenced_code(tmp_path, monkeypatch, body, covered, pending):
    asset = "art-source/fixture.png"
    licenses = tmp_path / "LICENSES.md"
    licenses.write_text("# Licencje\n" + body.format(asset=asset), encoding="utf-8")
    report = tmp_path / "report.json"
    monkeypatch.setattr(A, "LICENSES", licenses)
    monkeypatch.setattr(A, "tracked_files", lambda: [asset])
    monkeypatch.setattr(sys, "argv", ["audit.py", "--json", str(report)])

    assert A.main() == 0
    result = json.loads(report.read_text(encoding="utf-8"))
    assert result["total"] == 1
    assert result["covered"] == ([asset] if covered else [])
    assert result["unverified"] == ([] if covered else [asset])
    assert result["assets"][0]["covered_by"] == ([asset] if covered else [])
    assert result["assets"][0]["unverified_by"] == ([asset] if pending else [])


@pytest.mark.parametrize("spaces", range(5))
@pytest.mark.parametrize("indented_heading", ["opening", "closing"])
def test_audit_json_handles_atx_heading_indent(tmp_path, monkeypatch, spaces, indented_heading):
    pending = "art-source/fixture-pending.png"
    reviewed = "art-source/fixture-reviewed.png"
    opening_indent = " " * spaces if indented_heading == "opening" else ""
    closing_indent = " " * spaces if indented_heading == "closing" else ""
    licenses = tmp_path / "LICENSES.md"
    licenses.write_text(
        "# Licencje\n\n"
        f"{opening_indent}## UNVERIFIED\n\n"
        "  ### Szczegóły\n\n"
        "<!--\n   ## Przykład w komentarzu\n-->\n\n"
        "  ~~~markdown\n   ## Przykład w bloku kodu\n  ~~~\n\n"
        f"`{pending}`\n\n"
        f"{closing_indent}## Sprawdzone\n\n"
        f"`{reviewed}`\n",
        encoding="utf-8",
    )
    report = tmp_path / "report.json"
    monkeypatch.setattr(A, "LICENSES", licenses)
    monkeypatch.setattr(A, "tracked_files", lambda: [pending, reviewed])
    monkeypatch.setattr(sys, "argv", ["audit.py", "--json", str(report)])

    assert A.main() == 0
    result = json.loads(report.read_text(encoding="utf-8"))
    pending_paths = [pending]
    if spaces == 4:
        pending_paths = [] if indented_heading == "opening" else [pending, reviewed]
    assert result["total"] == 2
    assert result["unverified"] == pending_paths
    assert result["covered"] == [path for path in (pending, reviewed) if path not in pending_paths]
    assert result["suspicious"] == []
    for asset in result["assets"]:
        path = asset["path"]
        assert asset["unverified_by"] == ([path] if path in pending_paths else [])
        assert asset["covered_by"] == ([] if path in pending_paths else [path])


def test_unverified_section_patterns_do_not_cover(tmp_path, monkeypatch):
    lic = tmp_path / "LICENSES.md"
    lic.write_text(
        "# LICENSES\n\n| `x` | `art-source/a.png` | own |\n\n"
        "## UNVERIFIED — do uzupełnienia przez lidera\n\n| `y` | `art-source/b.png` | ? |\n",
        encoding="utf-8",
    )
    monkeypatch.setattr(A, "LICENSES", lic)
    pats = A.load_patterns()
    by_raw = {p.raw: p.unverified_only for p in pats}
    assert by_raw["art-source/a.png"] is False
    assert by_raw["art-source/b.png"] is True
    a = A.Asset(path="art-source/a.png", category="texture/photo/hdri")
    b = A.Asset(path="art-source/b.png", category="texture/photo/hdri")
    for asset, pats_ in ((a, pats), (b, pats)):
        for pat in pats_:
            if A.pattern_matches(pat.raw, asset.path):
                (asset.unverified_by if pat.unverified_only else asset.covered_by).append(pat.raw)
    assert a.status == "covered"
    assert b.status == "unverified"


def test_unverified_scope_follows_heading_depth(tmp_path, monkeypatch):
    lic = tmp_path / "LICENSES.md"
    lic.write_text(
        "# LICENSES\n"
        "## Materials\n"
        "### UNVERIFIED\n"
        "`art-source/pending.png`\n"
        "#### unverified details\n"
        "`art-source/nested-pending.png`\n"
        "#### Reviewed details\n"
        "`art-source/inherited.png`\n"
        "### Resolved\n"
        "`art-source/resolved.png`\n"
        "## UNVERIFIED models\n"
        "### Details\n"
        "`art-source/parent-pending.png`\n"
        "# Other assets\n"
        "`art-source/other.png`\n",
        encoding="utf-8",
    )
    monkeypatch.setattr(A, "LICENSES", lic)
    paths = {
        "art-source/pending.png": "unverified",
        "art-source/nested-pending.png": "unverified",
        "art-source/inherited.png": "unverified",
        "art-source/resolved.png": "covered",
        "art-source/parent-pending.png": "unverified",
        "art-source/other.png": "covered",
    }
    monkeypatch.setattr(A, "list_assets", lambda: [A.Asset(path, "texture/photo/hdri") for path in paths])

    rep = A.audit()

    assert {asset["path"]: asset["status"] for asset in rep["assets"]} == paths


def test_leading_wildcard_patterns_do_not_cover_shipped_assets():
    """Integracja r5: wzorzec bez katalogu zaczynający się od `*` (np. `*photo*`) dopasowuje się do dowolnego sufiksu
    ścieżki, więc „pokrywałby” każdy przyszły zasób gry o takiej nazwie i przypisywał mu cudzą licencję. Takie wzorce
    mogą pokrywać tylko robocze `artifacts/` i `docs/reports/`."""
    shipped = [a.path for a in A.list_assets() if not a.path.startswith(("artifacts/", "docs/reports/"))]
    bad = []
    for pat in A.load_patterns():
        if "/" in pat.raw or not pat.raw.startswith("*"):
            continue
        bad += [(pat.raw, p) for p in shipped if A.pattern_matches(pat.raw, p)]
    assert not bad, f"zbyt szerokie wzorce w docs/LICENSES.md pokrywają zasoby gry: {bad[:10]}"
