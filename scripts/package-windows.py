#!/usr/bin/env python3
"""Pack a Windows player folder (scripts/build-windows.ps1 output) into a distributable zip (ADR 0271).

    uv run --no-project python scripts/package-windows.py artifacts/win/kamion-0.1.0-<sha>-regions
    uv run --no-project python scripts/package-windows.py <build dir> --dry-run          # list what would ship
    uv run --no-project python scripts/package-windows.py <build dir> --release          # also fail on licence blockers

Output (default artifacts/dist/):
    kamion-<ver>-<sha>[-low][-regions][-dev][-dirty]-<content>-win64.zip   top folder of the same name inside
    kamion-<ver>-<sha>...-win64.zip.sha256                "<sha256>  <zip name>" (sha256sum format)
    kamion-<ver>-<sha>...-win64.json                      file list, sizes, excluded paths, warnings
<content> = 12 hex digits of the content hash of Kamion_Data (ADR 0276, scripts/postbuild-windows.py): Kamion.exe is the
same Unity stub in every build, so the git sha alone (or Kamion.exe.sha256) does not tell two builds apart. The hash is
recomputed here and must match build-id.json from the build (else exit 2: Kamion_Data changed after the build); a build
without build-id.json (before ADR 0276) gets one generated here.

The zip is reproducible for identical input and options: sorted entries, fixed timestamp and permissions.
README.txt includes a package date only when supplied with --package-date YYYY-MM-DD.
Stdlib only (Python >= 3.10). Exit codes: 0 ok, 2 bad input or publication failure, 3 --release and a licence blocker is still open.

What does NOT ship (Unity names its debug output so that it says so itself; see docs/12_DYSTRYBUCJA_PC.md §2):
  *_BurstDebugInformation_DoNotShip/, *_BackUpThisFolder_ButDontShipItWithYourGame/, *.pdb, plus the build
  metadata written by build-windows.ps1 / BuildCommands (build.json, Kamion.exe.sha256, Kamion.content.json,
  Kamion.top.txt, Kamion.variants.txt, Kamion_Data.sha256) and every root launcher (*.cmd with "-scene <x>",
  e.g. Kamion-<region>.cmd from build-windows.ps1) whose scene / region is not in this build (see build_scenes()).
What ships from the build root besides the player: build-id.json (content hash read by the game), Kamion-okno.cmd and
the Kamion-<region>.cmd launchers of the regions in this build (int-h3-s23 leader decision, ADR 0276 / 0271).
What is added: kamion-nav-odbl.zip and THIRD_PARTY_NOTICES.txt from the build's ODbL Assets snapshot,
README.txt (requirements D74, how to start, where logs are), SHA256SUMS.txt, collect-logs.ps1 + Zbierz-logi.cmd.
"""
from __future__ import annotations

import argparse
import fnmatch
import hashlib
import importlib.util
import io
import json
import re
import shutil
import sys
import tempfile
import zipfile
from dataclasses import dataclass, field
from datetime import date
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]


def _load_script(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), Path(__file__).with_name(name + ".py"))
    mod = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = mod
    spec.loader.exec_module(mod)
    return mod


postbuild = _load_script("postbuild-windows")   # ADR 0276: same hashes at build time and packaging
odbl = _load_script("export-odbl-derivative")
EXE_NAME = "Kamion.exe"            # BuildCommands.WindowsExeName
DATA_DIR = "Kamion_Data"           # Unity: <ProjectName>_Data next to the exe
ABOUT_RESOURCES = REPO / "game/Assets/_Project/UI/Resources"
ATTRIBUTIONS = ABOUT_RESOURCES / "About/attributions.txt"
ODBL_ZIP = "kamion-nav-odbl.zip"
CHECKSUM_LIST = "SHA256SUMS.txt"
README_TEMPLATE = REPO / "dist/windows/README.txt.in"
COLLECT_LOGS = REPO / "scripts/collect-logs.ps1"
PROJECT_SETTINGS = REPO / "game/ProjectSettings/ProjectSettings.asset"
EDITOR_BUILD_SETTINGS = REPO / "game/ProjectSettings/EditorBuildSettings.asset"
REGION_CATALOG = REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"   # RegionBuildList.CatalogAssetPath
WORLD_ROOT = "Assets/_Generated/World/"     # RegionScenes.GeneratedRoot: scenes of region <id> live in WORLD_ROOT + <id>/
CITY_PREFIX = "bialystok-"                  # RegionCatalog.CityPrefix

# Directory names (any depth) that never ship.
EXCLUDED_DIR_GLOBS = ("*_BurstDebugInformation_DoNotShip", "*_BackUpThisFolder_ButDontShipItWithYourGame", "*_DoNotShip")
# File names (any depth) that never ship.
EXCLUDED_FILE_GLOBS = ("*.pdb",)
# Build metadata in the player root (build-windows.ps1 / BuildCommands.WriteContentReport): useful for us, not players.
EXCLUDED_ROOT_FILES = ("build.json", "Kamion.exe.sha256", "Kamion.content.json", "Kamion.top.txt",
                       "Kamion.variants.txt", "Kamion_Data.sha256", ODBL_ZIP, "THIRD_PARTY_NOTICES.txt")
# Root launchers that jump into a scene ("... -scene <x> %*", Kamion-<region>.cmd) ship only when that scene is in the build
# (int-h3-s23: no developer-only exception any more; Kamion-knyszyn.cmd starts the knyszyn region for testers).
LAUNCHER_SCENE_RE = re.compile(r"(?:^|\s)-scene\s+\"?([^\s\"%]+)", re.I)
# BuildCommands.BuildWindows logs the final scene list: "[BUILD] Windows x64 → <exe> (...) scenes=[a, b, c]".
BUILD_LOG_SCENES_RE = re.compile(r"\[BUILD\] Windows x64 .*? scenes=\[([^\]]*)\]")
# Present only in Development builds (Unity manual, Windows standalone binaries: WinPixEventRuntime.dll).
DEV_MARKERS = ("WinPixEventRuntime.dll",)

# Fixed zip timestamp (DOS epoch is 1980; 2000-01-01 avoids tools that treat 1980 as "no date").
ZIP_DATE = (2000, 1, 1, 0, 0, 0)
FOLDER_RE = re.compile(r"^kamion-(?P<ver>\d+\.\d+\.\d+[0-9A-Za-z.+]*)-(?P<sha>[0-9a-f]{7,40})(?P<flags>(?:-[a-z]+)*)$")


@dataclass
class Plan:
    build_dir: Path
    version: str
    sha: str
    dirty: bool
    low: bool
    dev: bool
    regions: bool = False
    content: str = ""                                      # 12 hex digits (ADR 0276)
    build_id: dict | None = None                           # build-id.json to ship when the build had none
    recorded_id: dict | None = None                       # build identity and snapshot digest from postbuild
    files: list[Path] = field(default_factory=list)       # relative to build_dir, shipped
    excluded: list[str] = field(default_factory=list)     # relative posix paths (dirs end with '/')
    warnings: list[str] = field(default_factory=list)

    @property
    def name(self) -> str:
        flags = "".join(s for s, on in (("-low", self.low), ("-regions", self.regions), ("-dev", self.dev),
                                         ("-dirty", self.dirty)) if on)
        content = f"-{self.content}" if self.content else ""
        return f"kamion-{self.version}-{self.sha}{flags}{content}-win64"


class PackageError(Exception):
    def __init__(self, msg: str, code: int = 2):
        super().__init__(msg)
        self.code = code


class PackageRecoveryError(PackageError):
    """Keep the staging directory and publication lock for manual recovery."""


def is_excluded_dir(name: str) -> bool:
    return any(fnmatch.fnmatchcase(name, g) for g in EXCLUDED_DIR_GLOBS)


def is_excluded_file(rel: Path) -> bool:
    if any(fnmatch.fnmatchcase(rel.name.lower(), g) for g in EXCLUDED_FILE_GLOBS):
        return True
    return len(rel.parts) == 1 and rel.name in EXCLUDED_ROOT_FILES


# ---------------------------------------------------------------- scenes in the build (region launchers)

def _catalog(path: Path = REGION_CATALOG) -> dict:
    return json.loads(path.read_text(encoding="utf-8-sig"))


def resolve_region_id(cat: dict, token: str) -> str | None:
    """RegionCatalog.ResolveId: exact id, alias, or id without "bialystok-"; None when unknown."""
    t = (token or "").strip().lower()
    ids = [r["id"] for r in cat.get("regions", [])]
    if not t:
        return None
    if t in ids:
        return t
    for a in cat.get("aliases", []):
        if a.get("alias", "").lower() == t:
            return a.get("region")
    return CITY_PREFIX + t if CITY_PREFIX + t in ids else None


def resolve_regions(cat: dict, spec: str, errors: list[str]) -> list[str]:
    """RegionCatalog.Resolve (ids, aliases, sets, "all", ranges "a..b" and "a ... b"), in order, no duplicates."""
    ids = [r["id"] for r in cat.get("regions", [])]
    out: list[str] = []

    def add(i):
        if i not in out:
            out.append(i)

    def add_range(a, b, tok):
        if a not in ids or b not in ids:
            errors.append(f"range {tok!r}: unknown end")
            return
        x, y = ids.index(a), ids.index(b)
        for k in (range(x, y + 1) if x <= y else range(x, y - 1, -1)):
            add(ids[k])

    pending = None
    for t in (x for x in re.split(r"[,;\s\u00a0]+", spec or "") if x):
        if t in ("...", "…"):
            pending = out[-1] if out else None
            if pending is None:
                errors.append(f"{t!r} without a region before it")
            continue
        d = t.find("..")
        if 0 < d and d + 2 < len(t):
            add_range(resolve_region_id(cat, t[:d]), resolve_region_id(cat, t[d + 2:].lstrip(".")), t)
            pending = None
            continue
        if t.lower() == "all":
            for i in ids:
                add(i)
            pending = None
            continue
        st = next((x for x in cat.get("sets", []) if x.get("name", "").lower() == t.lower()), None)
        if st is not None:
            for r in st.get("regions", []):
                i = resolve_region_id(cat, r)
                add(i) if i else errors.append(f"set {st['name']}: unknown region {r!r}")
            pending = None
            continue
        one = resolve_region_id(cat, t)
        if one is None:
            errors.append(f"unknown region {t!r}")
        elif pending is not None:
            add_range(pending, one, f"{pending}...{one}")
        else:
            add(one)
        pending = None
    if pending is not None:
        errors.append("'...' without a region after it")
    return out


def _base_scenes(path: Path = EDITOR_BUILD_SETTINGS) -> list[str]:
    """Enabled scenes of EditorBuildSettings.asset (the list every build starts from, BuildCommands.ComposeBuildScenes)."""
    scenes, enabled = [], None
    for line in path.read_text(encoding="utf-8").splitlines():
        m = re.match(r"\s*-?\s*enabled:\s*(\d)", line)
        if m:
            enabled = m.group(1) == "1"
            continue
        m = re.match(r"\s*path:\s*(\S+\.unity)\s*$", line)
        if m and enabled:
            scenes.append(m.group(1))
    return scenes


def build_scenes(build_dir: Path, recorded: dict | None, info: dict, warnings: list[str]) -> list[str]:
    """Use scene paths saved with the verified build identity, or the log for older builds."""
    if recorded is not None and "scenePaths" in recorded:
        scenes = recorded["scenePaths"]
        if postbuild.valid_scene_paths(scenes):
            return scenes
        warnings.append("invalid build-id.json scenePaths: scene launchers (-scene) left out")
        return []
    log = info.get("log")
    if log:
        try:
            return postbuild.scenes_from_log(Path(log).read_text(encoding="utf-8-sig", errors="replace"),
                                             expected_exe=build_dir / EXE_NAME)
        except (OSError, postbuild.PostBuildError) as e:
            warnings.append(f"build log unusable: {e}")
    warnings.append("no recorded scene list or usable build log: scene launchers (-scene) left out")
    return []


def launcher_ships(rel: Path, build_dir: Path, scenes: list[str], regions: list[str], corridor: bool) -> bool:
    """A root *.cmd with "-scene <x>" ships only if <x> (region id / alias / scene name, as GameBootstrap.LaunchSceneFor)
    is in the build; Kamion-okno.cmd and other launchers without -scene always ship."""
    try:
        m = LAUNCHER_SCENE_RE.search((build_dir / rel).read_text(encoding="ascii", errors="replace"))
    except OSError:
        return False
    if not m:
        return True
    if rel.name.lower() in (postbuild.CORRIDOR_LAUNCHER.lower(), postbuild.CORRIDOR_D3D12_LAUNCHER.lower()):
        return corridor
    token = m.group(1)
    try:
        rid = resolve_region_id(_catalog(), token)
    except (OSError, ValueError):
        rid = None
    if rid is not None:
        return rid in regions
    return any(Path(s).stem.lower() == token.lower() for s in scenes)


def read_project_version() -> str | None:
    try:
        m = re.search(r"^\s*bundleVersion:\s*(\S+)\s*$", PROJECT_SETTINGS.read_text(encoding="utf-8"), re.M)
        return m.group(1) if m else None
    except OSError:
        return None


def read_build_json(build_dir: Path) -> dict:
    bj = build_dir / "build.json"
    if not bj.is_file():
        return {}
    try:
        return json.loads(bj.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError) as e:
        raise PackageError(f"build.json unreadable: {e}")


def identify(build_dir: Path, version: str | None, sha: str | None) -> tuple[str, str, bool, bool, bool, bool]:
    """Version / sha / flags from build.json (build-windows.ps1), else the folder name, else arguments."""
    info = read_build_json(build_dir)
    m = FOLDER_RE.match(build_dir.name)
    flags = m.group("flags").split("-") if m else []
    ver = version or info.get("version") or (m.group("ver") if m else None) or read_project_version()
    raw_sha = sha or info.get("sha") or (m.group("sha") + ("-dirty" if "dirty" in flags else "") if m else None)
    if not ver or not raw_sha:
        raise PackageError("cannot tell version/sha: pass --version and --sha (or keep build.json / the folder name)")
    dirty = raw_sha.endswith("-dirty") or "dirty" in flags
    clean_sha = raw_sha.removesuffix("-dirty")
    if not re.fullmatch(r"[0-9a-f]{7,40}", clean_sha):
        raise PackageError(f"sha does not look like a git sha: {raw_sha!r}")
    if not re.fullmatch(r"\d+\.\d+\.\d+[0-9A-Za-z.+-]*", ver):
        raise PackageError(f"version is not semver-like: {ver!r}")
    low = bool(info.get("worldHigh") is False) or "low" in flags
    dev = bool(info.get("development")) or "dev" in flags
    # Review #134 P2-1: a build with region scenes must not get the name of the default build of the same commit.
    regions = bool(info.get("regions") or info.get("regionsFile") or info.get("regionIds")) or "regions" in flags
    return ver, clean_sha, dirty, low, dev, regions


def plan_package(build_dir: Path, version: str | None = None, sha: str | None = None,
                 allow_dev: bool = False, allow_dirty: bool = False) -> Plan:
    build_dir = build_dir.resolve()
    if not build_dir.is_dir():
        raise PackageError(f"not a directory: {build_dir}")
    if not (build_dir / EXE_NAME).is_file():
        raise PackageError(f"{EXE_NAME} missing in {build_dir}")
    if not (build_dir / DATA_DIR).is_dir():
        raise PackageError(f"{DATA_DIR}/ missing in {build_dir}")
    if not (build_dir / "UnityPlayer.dll").is_file():
        raise PackageError(f"UnityPlayer.dll missing in {build_dir}")
    ver, s, dirty, low, dev, regions = identify(build_dir, version, sha)
    plan = Plan(build_dir, ver, s, dirty, low, dev, regions)
    try:
        entries = postbuild.data_manifest(build_dir)
        recorded = postbuild.read_build_id(build_dir)
    except postbuild.PostBuildError as e:
        raise PackageError(str(e))
    current = postbuild.build_id(entries, (recorded or {}).get("gitSha") or s)
    if recorded is None:
        plan.build_id = current
        plan.warnings.append(f"{postbuild.BUILD_ID} missing (build before ADR 0276): generated now from {postbuild.DATA_DIR}/")
    elif recorded.get("contentSha256") != current["contentSha256"]:
        raise PackageError(f"{postbuild.DATA_DIR}/ changed after the build: {postbuild.BUILD_ID} says "
                           f"{recorded.get('contentHash')}, the folder hashes to {current['contentHash']} - rebuild")
    elif recorded["contentHash"] != current["contentHash"]:
        raise PackageError(f"{postbuild.BUILD_ID}: contentHash does not match {postbuild.DATA_DIR}/")
    elif recorded.get("gitSha") and recorded["gitSha"] not in (s, f"{s}-dirty" if dirty else s):
        raise PackageError(f"{postbuild.BUILD_ID}: gitSha does not match the package revision")
    info = read_build_json(build_dir)
    for key in ("contentHash", "contentSha256"):
        if key in info and info[key] != current[key]:
            raise PackageError(f"build.json: {key} does not match {postbuild.DATA_DIR}/")
    plan.content = current["contentHash"]
    plan.recorded_id = recorded
    scenes = build_scenes(build_dir, recorded, info, plan.warnings)
    regions = postbuild.regions_from_scenes(scenes)
    corridor = postbuild.corridor_ready(regions, postbuild.tile_regions_from_scenes(scenes))

    for p in sorted(build_dir.rglob("*")):
        rel = p.relative_to(build_dir)
        hit = next((i for i, part in enumerate(rel.parts)
                    if is_excluded_dir(part) or (i == 0 and part == postbuild.ODBL_ASSETS)), None)
        if hit is not None:
            if hit == len(rel.parts) - 1 and p.is_dir():      # report the top excluded folder once
                plan.excluded.append(rel.as_posix() + "/")
            continue
        if p.is_symlink():
            plan.warnings.append(f"symlink skipped: {rel.as_posix()}")
            continue
        if p.is_dir():
            continue
        if is_excluded_file(rel):
            plan.excluded.append(rel.as_posix())
            continue
        if len(rel.parts) == 1 and rel.suffix.lower() == ".cmd" and (
                not launcher_ships(rel, build_dir, scenes, regions, corridor)):
            plan.excluded.append(rel.as_posix())
            continue
        if len(rel.parts) == 1 and rel.name in DEV_MARKERS:
            plan.dev = True
        plan.files.append(rel)

    if plan.dev and not allow_dev:
        raise PackageError("Development build (WinPixEventRuntime.dll / -dev): pass --allow-dev to pack it for testers")
    if plan.dirty and not allow_dirty:
        raise PackageError("build from a dirty checkout (sha ends with -dirty): pass --allow-dirty or rebuild from a clean commit")
    if plan.dirty:
        plan.warnings.append("dirty checkout: the zip is not reproducible from the commit alone")
    return plan


# ---------------------------------------------------------------- notices / readme

def render_notices(attributions: Path = ATTRIBUTIONS, resources: Path = ABOUT_RESOURCES, *, offer: bool = True) -> str:
    """Plain-text THIRD_PARTY_NOTICES from the in-game "Informacje" document (same format as AttributionDocument)."""
    out = ["KAMION — informacje o licencjach i atrybucje (THIRD_PARTY_NOTICES)",
           "Na podstawie tekstu ekranu „Informacje” w menu gry.", ""]
    for line in attributions.read_text(encoding="utf-8-sig").splitlines():
        if line.startswith("#") or (not offer and ODBL_ZIP in line):
            continue
        if line.startswith("@include "):
            inc = resources / (line[len("@include "):].strip() + ".txt")
            if not inc.is_file():
                raise PackageError(f"@include target missing: {inc}")
            out.extend(inc.read_text(encoding="utf-8-sig").rstrip("\n").splitlines())
            out.append("")
        elif line.startswith("== "):
            t = line[3:].strip()
            out += [t, "-" * len(t)]
        elif line.startswith("= "):
            t = line[2:].strip()
            out += ["", t.upper(), "=" * len(t)]
        else:
            out.append(line.rstrip())
    text = "\n".join(out).rstrip() + "\n"
    return re.sub(r"\n{3,}", "\n\n", text)


def licence_blockers(attributions: Path = ATTRIBUTIONS) -> list[str]:
    """Open P0 items still marked in the attribution source (docs/reports/LICENSES-AUDIT-S20.md)."""
    text = attributions.read_text(encoding="utf-8-sig")
    found = []
    if "R-P0-2" in text:
        found.append("R-P0-2: the build still ships the old attribution text")
    if re.search(r"\[ADRES", text):
        found.append("placeholder [ADRES …] in the attribution text")
    return found


def navigation_offer(plan: Plan) -> tuple[bytes, str]:
    root = plan.build_dir / postbuild.ODBL_ASSETS
    recorded = plan.recorded_id or {}
    expected = recorded.get("odblAssetsSha256")
    if not expected or not postbuild.snapshot_matches_player(plan.build_dir, recorded["contentSha256"]):
        raise ValueError("no ODbL Assets snapshot bound to build-id.json; rebuild with build-windows.ps1")
    entries = postbuild.data_manifest(plan.build_dir, postbuild.ODBL_ASSETS)
    if postbuild.content_sha256(entries) != expected:
        raise ValueError("ODbL Assets snapshot changed since the build")
    assets = root / "Assets"
    resources = assets / ABOUT_RESOURCES.relative_to(REPO / "game/Assets")
    attributions = resources / "About/attributions.txt"
    blockers = licence_blockers(attributions)
    text = attributions.read_text(encoding="utf-8-sig")
    osm = re.search(r"^== OpenStreetMap\n(.*?)(?=^=|\Z)", text, re.M | re.S)
    # Sekcja OSM musi wskazywać plik oferty ODbL; brzmienie zdania może się zmieniać (teksty UI).
    if not osm or not any(ODBL_ZIP in line for line in osm[1].splitlines()
                          if not line.lstrip().startswith(("#", "@include "))):
        blockers.append(f"the built OpenStreetMap section must name {ODBL_ZIP}")
    notices = render_notices(attributions, resources)
    for required in (ODBL_ZIP, odbl.ATTRIBUTION, "opendatacommons.org/licenses/odbl/1-0/",
                     "Główny Urząd Geodezji i Kartografii"):
        if required not in notices:
            blockers.append(f"missing built attribution: {required}")
    if blockers:
        raise ValueError("; ".join(blockers))
    archive = io.BytesIO()
    odbl.write_archive(assets, archive)
    return archive.getvalue(), notices


def verify_release_review(path: Path | None, plan: Plan, archive_sha: str) -> None:
    if path is None:
        raise ValueError("missing --odbl-review for this build (docs/12_DYSTRYBUCJA_PC.md §5)")
    review = json.loads(path.read_text(encoding="utf-8-sig"))
    expected = {
        "contentSha256": plan.recorded_id["contentSha256"],
        "odblZipSha256": archive_sha,
        "mixedDataReviewed": True,
        "derivativeScopeReviewed": True,
        "freeUnrestrictedAccess": True,
    }
    if not isinstance(review, dict) or any(
        key not in review or type(review[key]) is not type(value) or review[key] != value
        for key, value in expected.items()
    ):
        raise ValueError("ODbL review does not confirm all conditions for this build and ZIP")


def parse_package_date(value: str) -> date:
    try:
        parsed = date.fromisoformat(value)
        if parsed.isoformat() == value:
            return parsed
    except ValueError:
        pass
    raise argparse.ArgumentTypeError("expected a valid date in YYYY-MM-DD format")


def render_readme(plan: Plan, template: Path = README_TEMPLATE, *, package_date: date | None = None) -> str:
    text = template.read_text(encoding="utf-8-sig")
    date_label = f"   data paczki {package_date.isoformat()}" if package_date is not None else ""
    values = {"name": plan.name, "version": plan.version, "sha": plan.sha,
              "packagedate": date_label, "content": plan.content or "—",
              "flags": ", ".join(f for f, on in (("Low", plan.low), ("regiony", plan.regions), ("Development", plan.dev),
                                                 ("dirty", plan.dirty)) if on) or "—"}
    for k, v in values.items():
        text = text.replace("{" + k + "}", v)
    if re.search(r"\{[a-z]+\}", text):
        raise PackageError(f"unfilled placeholder in {template}")
    return text.replace("\r\n", "\n").replace("\n", "\r\n")   # Notepad-friendly


# ---------------------------------------------------------------- zip

def _sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def _zinfo(arcname: str, size: int) -> zipfile.ZipInfo:
    zi = zipfile.ZipInfo(arcname, ZIP_DATE)
    zi.compress_type = zipfile.ZIP_DEFLATED
    zi.external_attr = 0o644 << 16
    zi.create_system = 0          # MS-DOS: same bytes on every OS
    zi.file_size = size
    return zi


def _package_items(plan: Plan, extra: dict[str, bytes]) -> list[tuple[str, Path | bytes]]:
    items: list[tuple[str, Path | bytes]] = [(rel.as_posix(), plan.build_dir / rel) for rel in plan.files]
    items.extend(extra.items())
    paths = {}
    for arc in [CHECKSUM_LIST, *(name for name, _ in items)]:
        # Compare Windows extraction paths while preserving the original ZIP spelling.
        key = tuple(part.rstrip(" .").casefold() for part in arc.split("/"))
        if key in paths:
            raise PackageError(f"conflicting ZIP paths: {paths[key]!r} and {arc!r}")
        paths[key] = arc
    for key, arc in paths.items():
        for depth in range(1, len(key)):
            parent = key[:depth]
            if parent in paths:
                raise PackageError(f"conflicting ZIP paths: {paths[parent]!r} and {arc!r} (file and directory)")
    return sorted(items, key=lambda item: item[0])


def _stage_package(plan: Plan, zip_path: Path, items: list[tuple[str, Path | bytes]], compresslevel: int) -> dict:
    root = plan.name
    sums: list[tuple[str, str]] = []
    entries: list[dict] = []
    with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=compresslevel, allowZip64=True) as zf:
        for arc, src in items:
            if isinstance(src, Path):
                size = src.stat().st_size
                zi = _zinfo(f"{root}/{arc}", size)
                h = hashlib.sha256()
                with src.open("rb") as fin, zf.open(zi, "w", force_zip64=size >= zipfile.ZIP64_LIMIT) as fout:
                    for chunk in iter(lambda: fin.read(1 << 20), b""):
                        h.update(chunk)
                        fout.write(chunk)
                digest = h.hexdigest()
            else:
                size = len(src)
                zf.writestr(_zinfo(f"{root}/{arc}", size), src)
                digest = hashlib.sha256(src).hexdigest()
            sums.append((digest, arc))
            entries.append({"path": arc, "bytes": size, "sha256": digest})
        listing = "".join(f"{d}  {a}\n" for d, a in sums).encode("utf-8")
        zf.writestr(_zinfo(f"{root}/{CHECKSUM_LIST}", len(listing)), listing)
    zip_sha = _sha256_file(zip_path)
    zip_path.with_suffix(".zip.sha256").write_text(f"{zip_sha}  {zip_path.name}\n", encoding="ascii", newline="\n")
    return {
        "name": plan.name, "version": plan.version, "sha": plan.sha, "contentHash": plan.content, "dirty": plan.dirty,
        "low": plan.low, "regions": plan.regions, "development": plan.dev, "zip": zip_path.name, "zipSha256": zip_sha, "zipBytes": zip_path.stat().st_size,
        "files": len(entries), "payloadBytes": sum(e["bytes"] for e in entries),
        "excluded": plan.excluded, "warnings": plan.warnings, "entries": entries,
    }


def _publish_package(staged: tuple[Path, ...], out_dir: Path, lock: Path, backups: Path) -> None:
    """Serialize writers for this name and keep the previous files until every replacement succeeds."""
    try:
        lock.mkdir()
    except FileExistsError as e:
        raise PackageError(f"package publication locked: {lock}; retry after the current publisher finishes") from e

    keep_backups = False
    try:
        for source in staged:
            target = out_dir / source.name
            backup = backups / target.name
            if target.is_dir():
                raise IsADirectoryError(f"package output is a directory: {target}")
            try:
                target.replace(backup)
            except FileNotFoundError:
                pass  # First publication or a missing file from an older package.
            source.replace(target)
    except BaseException:
        keep_backups = True
        rollback_errors = []
        for source in reversed(staged):
            target = out_dir / source.name
            try:
                try:
                    (backups / target.name).replace(target)
                except FileNotFoundError:
                    if not source.exists():  # The staged file moved into place without a predecessor.
                        target.unlink()
            except OSError as e:
                rollback_errors.append(str(e))
        if rollback_errors:
            raise PackageRecoveryError(
                f"package rollback incomplete; recovery directory {backups} (lock retained at {lock}): "
                + "; ".join(rollback_errors)
            )
        keep_backups = False
        raise
    finally:
        if not keep_backups:
            try:
                lock.rmdir()
            except OSError as e:
                print(f"WARNING: cannot release publication lock {lock}: {e}", file=sys.stderr)


def write_package(plan: Plan, out_dir: Path, extra: dict[str, bytes], compresslevel: int = 6) -> dict:
    items = _package_items(plan, extra)
    out_dir.mkdir(parents=True, exist_ok=True)
    stage = Path(tempfile.mkdtemp(prefix=".pack-", dir=out_dir))
    keep_stage = False
    try:
        zip_path = stage / f"{plan.name}.zip"
        manifest_path = stage / f"{plan.name}.json"
        manifest = _stage_package(plan, zip_path, items, compresslevel)
        manifest_path.write_text(json.dumps(manifest, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        backups = stage / "previous"
        backups.mkdir()
        _publish_package((zip_path, zip_path.with_suffix(".zip.sha256"), manifest_path),
                         out_dir, out_dir / f".{plan.name}.publish-lock", backups)
        return manifest
    except PackageRecoveryError:
        keep_stage = True
        raise
    finally:
        if not keep_stage:
            try:
                shutil.rmtree(stage)
            except OSError as e:
                print(f"WARNING: cannot clean package staging directory {stage}: {e}", file=sys.stderr)


def extras(plan: Plan, notices: str | None = None, *, package_date: date | None = None) -> dict[str, bytes]:
    if notices is None:
        notices = render_notices(offer=False)
    out = {
        "THIRD_PARTY_NOTICES.txt": notices.replace("\n", "\r\n").encode("utf-8-sig"),
        "README.txt": render_readme(plan, package_date=package_date).encode("utf-8-sig"),
    }
    if plan.build_id is not None:
        out[postbuild.BUILD_ID] = (json.dumps(plan.build_id, indent=1) + "\n").encode("utf-8")
    if COLLECT_LOGS.is_file():
        out["collect-logs.ps1"] = COLLECT_LOGS.read_bytes()
        # Review #134 P2-2: crash dumps are binary - the user name in them is not replaced; say so before the tester sends them.
        out["Zbierz-logi.cmd"] = ('@echo off\r\n'
                                  'echo Uwaga: zrzuty awarii (*.dmp) moga zawierac nazwe uzytkownika Windows - nie sa anonimizowane.\r\n'
                                  'echo Logi i tekstowe raporty awarii bez zrzutow: Zbierz-logi.cmd -NoCrashes\r\n'
                                  'powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0collect-logs.ps1" %*\r\n'
                                  'pause\r\n').encode("ascii")
    else:
        plan.warnings.append("scripts/collect-logs.ps1 missing - tester log collector not packed")
    return out


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("build_dir", type=Path, help="folder with Kamion.exe (artifacts/win/kamion-<ver>-<sha>...)")
    ap.add_argument("--out-dir", type=Path, default=REPO / "artifacts/dist")
    ap.add_argument("--version", help="override version (default: build.json / folder name / ProjectSettings)")
    ap.add_argument("--sha", help="override git sha (must agree with build-id.json when it records a revision)")
    ap.add_argument("--allow-dev", action="store_true", help="pack a Development build (testers only)")
    ap.add_argument("--allow-dirty", action="store_true", help="pack a build from a dirty checkout (testers only)")
    ap.add_argument("--release", action="store_true", help="public release: fail on dev/dirty and on open licence blockers")
    ap.add_argument("--odbl-review", type=Path, help="release review for these exact build and ODbL archive hashes")
    ap.add_argument("--package-date", type=parse_package_date, metavar="YYYY-MM-DD",
                    help="include this fixed package date in README.txt (default: omit the date)")
    ap.add_argument("--dry-run", action="store_true", help="print the plan, write nothing")
    ap.add_argument("--compresslevel", type=int, default=6)
    a = ap.parse_args(argv)
    try:
        if a.release and (a.allow_dev or a.allow_dirty):
            raise PackageError("--release cannot be combined with --allow-dev / --allow-dirty")
        plan = plan_package(a.build_dir, a.version, a.sha, a.allow_dev, a.allow_dirty)
        archive = None
        notices = None
        try:
            archive, notices = navigation_offer(plan)
        except (OSError, ValueError, postbuild.PostBuildError, PackageError) as e:
            if a.release:
                raise PackageError(f"public release blocked: {e}", 3) from e
            if plan.recorded_id and plan.recorded_id.get("odblAssetsSha256"):
                raise PackageError(f"cannot package build with invalid ODbL snapshot: {e}") from e
            plan.warnings.append(f"internal/tester package only: {e}")
        if archive is not None:
            digest = hashlib.sha256(archive).hexdigest()
            print(f"ODbL    content={plan.content} sha256={digest} bytes={len(archive)}")
            if a.release:
                try:
                    verify_release_review(a.odbl_review, plan, digest)
                except (OSError, ValueError) as e:
                    raise PackageError(f"public release blocked: {e}", 3) from e
        ex = extras(plan, notices, package_date=a.package_date)
        if archive is not None:
            ex[ODBL_ZIP] = archive
        payload = sum((plan.build_dir / f).stat().st_size for f in plan.files)
        print(f"package  {plan.name}.zip  ({len(plan.files)} build files, {payload / 2**20:,.1f} MB before compression)")
        for e in plan.excluded:
            print(f"  exclude {e}")
        for k in sorted(ex):
            print(f"  add     {k}")
        for w in plan.warnings:
            print(f"  WARNING {w}")
        if a.dry_run:
            _package_items(plan, ex)
            return 0
        try:
            m = write_package(plan, a.out_dir, ex, a.compresslevel)
        except OSError as e:
            raise PackageError(f"cannot publish package in {a.out_dir}: {e}") from e
        print(f"ZIP    {a.out_dir / m['zip']}  {m['zipBytes'] / 2**20:,.1f} MB, {m['files']} files")
        print(f"SHA256 {m['zipSha256']}")
        return 0
    except PackageError as e:
        print(f"ERROR: {e}", file=sys.stderr)
        return e.code


if __name__ == "__main__":
    sys.exit(main())
