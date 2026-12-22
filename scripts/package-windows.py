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
The SHA-256 of Kamion.exe must match any declarations in build.json and Kamion.exe.sha256.
Legacy builds without either declaration get a warning. The EXE written to ZIP must still match the plan.
UnityPlayer.dll and the selected scripting backend DLL must be nonempty and match
their planned SHA-256 and size.

The zip is reproducible for identical input: sorted entries, fixed timestamp, fixed permissions.
Stdlib only (Python >= 3.10). Exit codes: 0 ok, 2 bad input (missing exe/data, dev or dirty build without the
allow flag), 3 --release and a licence blocker is still open.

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
EXE_SHA_FILE = f"{EXE_NAME}.sha256"
UNITY_PLAYER_DLL = "UnityPlayer.dll"
DATA_DIR = "Kamion_Data"           # Unity: <ProjectName>_Data next to the exe
MONO_RUNTIME_DLL = Path("MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll")
IL2CPP_RUNTIME_DLL = Path("GameAssembly.dll")
IL2CPP_DATA = Path(DATA_DIR) / "il2cpp_data"
ABOUT_RESOURCES = REPO / "game/Assets/_Project/UI/Resources"
AUDIO_MANIFEST = REPO / "game/Assets/_Project/Audio/Voice/gps_manifest.json"   # GPS voice bank version (audyt pkt 3)
ATTRIBUTIONS = ABOUT_RESOURCES / "About/attributions.txt"
ODBL_ZIP = "kamion-nav-odbl.zip"
NOTICES_NAME = "THIRD_PARTY_NOTICES.txt"
README_NAME = "README.txt"
SUMS_NAME = "SHA256SUMS.txt"
COLLECT_SCRIPT_NAME = "collect-logs.ps1"
COLLECT_LAUNCHER_NAME = "Zbierz-logi.cmd"
README_TEMPLATE = REPO / "dist/windows/README.txt.in"
COLLECT_LOGS = REPO / "scripts" / COLLECT_SCRIPT_NAME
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
EXCLUDED_ROOT_FILES = ("build.json", EXE_SHA_FILE, "Kamion.content.json", "Kamion.top.txt",
                       "Kamion.variants.txt", "Kamion_Data.sha256")
# These root paths belong to the packager, including when an optional extra is unavailable.
GENERATED_ROOT_PATHS = frozenset(name.casefold() for name in (
    ODBL_ZIP, NOTICES_NAME, README_NAME, SUMS_NAME, COLLECT_SCRIPT_NAME, COLLECT_LAUNCHER_NAME,
))
# Root launchers that jump into a scene ("... -scene <x> %*", Kamion-<region>.cmd) ship only when that scene is in the build
# (int-h3-s23: no developer-only exception any more; Kamion-knyszyn.cmd starts the knyszyn region for testers).
LAUNCHER_SCENE_RE = re.compile(r"(?:^|\s)-scene\s+\"?([^\s\"%]+)", re.I)
# BuildCommands.BuildWindows logs the final scene list: "[BUILD] Windows x64 → <exe> (...) scenes=[a, b, c]".
# Present only in Development builds (Unity manual, Windows standalone binaries: WinPixEventRuntime.dll).
DEV_MARKERS = ("WinPixEventRuntime.dll",)

# Fixed zip timestamp (DOS epoch is 1980; 2000-01-01 avoids tools that treat 1980 as "no date").
ZIP_DATE = (2000, 1, 1, 0, 0, 0)
FOLDER_RE = re.compile(r"^kamion-(?P<ver>\d+\.\d+\.\d+[0-9A-Za-z.+]*)-(?P<sha>[0-9a-f]{7,40})(?P<flags>(?:-[a-z]+)*)$")
SHA256_RE = re.compile(r"[0-9a-fA-F]{64}")
EXE_SHA_LINE_RE = re.compile(rf"({SHA256_RE.pattern})  {re.escape(EXE_NAME)}\n?")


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
    logged_scenes: list[str] | None = None                # actual scene paths from the Unity build log
    files: list[Path] = field(default_factory=list)       # relative to build_dir, shipped
    excluded: list[str] = field(default_factory=list)     # relative posix paths (dirs end with '/')
    warnings: list[str] = field(default_factory=list)
    expected_files: dict[str, tuple[str, int]] = field(default_factory=dict)  # path -> (SHA-256, bytes)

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
        m = re.match(r"\s*path:\s*(.+?\.unity)\s*$", line)
        if m and enabled:
            scenes.append(m.group(1))
    return scenes


def logged_build_scenes(info: dict) -> list[str] | None:
    """Read the scene list emitted by BuildCommands after resolving -RegionsAllowMissing."""
    log = info.get("log")
    if isinstance(log, str) and log:
        try:
            return postbuild.scenes_from_log(Path(log).read_text(encoding="utf-8-sig", errors="replace"))
        except (OSError, ValueError, postbuild.PostBuildError):
            pass
    return None


def build_scenes(info: dict, warnings: list[str], logged_scenes: list[str] | None) -> list[str] | None:
    """Prefer the final log. Only postbuild regionIds confirm Low scenes without it."""
    if logged_scenes is not None:
        return logged_scenes
    if not info:
        warnings.append("no build.json: scenes of the build unknown, scene launchers (-scene) left out")
        return None
    # regions and regionsFile are requests. Older builds do not record RegionsAllowMissing.
    ids = info.get("regionIds")
    scenes = []
    if isinstance(ids, list):
        scenes = [postbuild.scene_path(r) for r in ids
                  if isinstance(r, str) and postbuild.REGION_ID_RE.fullmatch(r)]
    try:
        scenes.extend(s for s in _base_scenes() if not s.startswith(WORLD_ROOT))
    except (OSError, ValueError) as e:
        warnings.append(f"base scenes unknown ({e})")
    return scenes


def launcher_ships(rel: Path, build_dir: Path, scenes: list[str] | None) -> bool:
    """The loop needs all four scene variants, which the Low-only metadata fallback cannot supply."""
    if rel.name.casefold() == postbuild.KTL_TEST_LAUNCHER.casefold():
        return False
    if rel.name.casefold() == postbuild.LOOP_LAUNCHER.casefold():
        return postbuild.loop_ready(scenes) and (build_dir / rel).read_bytes() == postbuild.LOOP_BYTES
    if any(rel.name.lower() == name.lower() for name in postbuild.CORRIDOR_LAUNCHERS):
        if scenes is None or not postbuild.corridor_ready(
                postbuild.regions_from_scenes(scenes), postbuild.tile_regions_from_scenes(scenes)):
            return False
    try:
        m = LAUNCHER_SCENE_RE.search((build_dir / rel).read_text(encoding="ascii", errors="replace"))
    except OSError:
        return False
    if not m:
        return True
    if scenes is None:
        return False
    token = m.group(1)
    try:
        rid = resolve_region_id(_catalog(), token)
    except (OSError, ValueError):
        rid = None
    if rid is not None:
        return postbuild.scene_path(rid) in scenes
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
        info = json.loads(bj.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError) as e:
        raise PackageError(f"build.json unreadable: {e}") from e
    if not isinstance(info, dict):
        raise PackageError("build.json: expected a JSON object")
    for key in ("sha", "version"):
        if key in info and not isinstance(info[key], str):
            raise PackageError(f"build.json: {key} must be a string")
    return info


def plan_exe(exe: Path, info: dict, warnings: list[str]) -> tuple[str, int]:
    """Validate the EXE and capture the digest and size needed when writing the ZIP."""
    size = exe.stat().st_size
    if size == 0:
        raise PackageError(f"{exe}: empty file (0 bytes)")
    declarations = {}
    if "exeSha256" in info:
        source = "build.json: exeSha256"
        value = info["exeSha256"]
        if not isinstance(value, str) or not SHA256_RE.fullmatch(value):
            raise PackageError(f"{source} must be a 64-digit hexadecimal SHA-256")
        declarations[source] = value.lower()
    sidecar = exe.with_name(EXE_SHA_FILE)
    if sidecar.exists() or sidecar.is_symlink():
        try:
            line = sidecar.read_text(encoding="ascii")
        except (OSError, UnicodeError) as e:
            raise PackageError(f"{EXE_SHA_FILE} unreadable: {e}") from e
        match = EXE_SHA_LINE_RE.fullmatch(line)
        if not match:
            raise PackageError(f"{EXE_SHA_FILE}: expected '<64-digit SHA-256>  {EXE_NAME}'")
        declarations[EXE_SHA_FILE] = match[1].lower()
    if len(set(declarations.values())) > 1:
        raise PackageError(f"{EXE_NAME}: SHA-256 declarations disagree ({', '.join(declarations)})")
    digest = _sha256_file(exe)
    for source, expected in declarations.items():
        if digest != expected:
            raise PackageError(f"{EXE_NAME}: SHA-256 does not match {source} (expected {expected}, got {digest})")
    if not declarations:
        warnings.append(f"{EXE_NAME} SHA-256 not verified against build metadata: no exeSha256 in build.json or {EXE_SHA_FILE}")
    return digest, size


def plan_dll(path: Path) -> tuple[str, int]:
    if path.is_symlink():
        raise PackageError(f"{path.as_posix()}: expected a regular file, got a symlink")
    if not path.is_file():
        raise PackageError(f"{path.name} missing or not a regular file: {path.as_posix()}")
    size = path.stat().st_size
    if size == 0:
        raise PackageError(f"{path.as_posix()}: empty file (0 bytes)")
    return _sha256_file(path), size


def backend_runtime(build_dir: Path) -> Path:
    for relative in (IL2CPP_RUNTIME_DLL, IL2CPP_DATA):
        marker = build_dir / relative
        if not (marker.exists() or marker.is_symlink()):
            continue
        mono = build_dir / MONO_RUNTIME_DLL.parts[0]
        if mono.exists() or mono.is_symlink():
            raise PackageError(f"conflicting scripting backend markers: {mono.as_posix()} and {marker.as_posix()}")
        return IL2CPP_RUNTIME_DLL
    # Mono is the default Windows backend (ADR 0271), including products with a missing runtime tree.
    return MONO_RUNTIME_DLL


def identify(build_dir: Path, info: dict, version: str | None, sha: str | None) -> tuple[str, str, bool, bool, bool, bool]:
    """Resolve identity using CLI overrides, build metadata and the folder name."""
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
    exe = build_dir / EXE_NAME
    if not exe.is_file():
        raise PackageError(f"{EXE_NAME} missing in {build_dir}")
    if exe.is_symlink():
        raise PackageError(f"{EXE_NAME}: expected a regular file, got a symlink")
    if not (build_dir / DATA_DIR).is_dir():
        raise PackageError(f"{DATA_DIR}/ missing in {build_dir}")
    unity_player = build_dir / UNITY_PLAYER_DLL
    expected_unity_player = plan_dll(unity_player)
    runtime = backend_runtime(build_dir)
    expected_runtime = plan_dll(build_dir / runtime)
    info = read_build_json(build_dir)
    ver, s, dirty, low, dev, regions = identify(build_dir, info, version, sha)
    plan = Plan(build_dir, ver, s, dirty, low, dev, regions)
    expected_exe = plan_exe(exe, info, plan.warnings)
    try:
        entries = postbuild.data_manifest(build_dir)
    except postbuild.PostBuildError as e:
        raise PackageError(str(e))
    plan.expected_files = {path: (digest, size) for path, digest, size in entries}
    plan.expected_files[exe.resolve().name] = expected_exe
    plan.expected_files[unity_player.resolve().name] = expected_unity_player
    id_paths = [p for p in build_dir.iterdir()
                if p.name.casefold() == postbuild.BUILD_ID and not p.is_dir()]
    if len(id_paths) > 1:
        raise PackageError(f"{postbuild.BUILD_ID}: multiple input files differ only in case")
    id_path = next(iter(id_paths), None)
    recorded = None
    if id_path is not None:
        if id_path.is_symlink() or not id_path.is_file():
            raise PackageError(f"{id_path.name}: expected a regular file")
        try:
            id_bytes = id_path.read_bytes()
            recorded = postbuild.parse_build_id(id_bytes)
        except (OSError, postbuild.PostBuildError) as e:
            raise PackageError(str(e)) from e
        plan.expected_files[postbuild.BUILD_ID] = (hashlib.sha256(id_bytes).hexdigest(), len(id_bytes))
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
    for key in ("contentHash", "contentSha256"):
        if key in info and info[key] != current[key]:
            raise PackageError(f"build.json: {key} does not match {postbuild.DATA_DIR}/")
    plan.content = current["contentHash"]
    plan.recorded_id = recorded
    plan.logged_scenes = logged_build_scenes(info)
    scenes = build_scenes(info, plan.warnings, plan.logged_scenes)

    for p in sorted(build_dir.rglob("*")):
        rel = p.relative_to(build_dir)
        root_name = rel.parts[0].casefold()
        if root_name in GENERATED_ROOT_PATHS or (root_name == postbuild.BUILD_ID and p != id_path):
            if len(rel.parts) == 1:
                plan.excluded.append(rel.as_posix() + ("/" if p.is_dir() else ""))
            continue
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
                not launcher_ships(rel, build_dir, scenes)):
            if plan.logged_scenes is None:
                plan.warnings.append(f"{rel.name} excluded: build log unavailable, target unconfirmed "
                                     "(RegionsAllowMissing may skip requested regions)")
            plan.excluded.append(rel.as_posix())
            continue
        if rel == Path(postbuild.LOOP_LAUNCHER):
            data = postbuild.LOOP_BYTES
            plan.expected_files[rel.as_posix()] = (hashlib.sha256(data).hexdigest(), len(data))
        if len(rel.parts) == 1 and rel.name in DEV_MARKERS:
            plan.dev = True
        plan.files.append(rel)

    shipped_runtime = next((rel for rel in plan.files if rel == runtime), None)
    if shipped_runtime is None:
        raise PackageError(f"{runtime.as_posix()}: required runtime missing from the package plan")
    plan.expected_files[shipped_runtime.as_posix()] = expected_runtime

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


def navigation_region_roster(scenes: list[str] | None) -> set[str]:
    """One ID per built region across standalone and streamed Low/High scenes (RegionScenes.cs)."""
    source = "cannot verify ODbL region roster from the original Unity log (build.json 'log')"
    if not scenes:
        raise ValueError(f"{source}: missing readable '[BUILD] Windows x64 ... scenes=[...]' line")
    regions: set[str] = set()
    for path in scenes:
        if not path.startswith(WORLD_ROOT):
            continue
        match = re.fullmatch(r"([a-z0-9-]+)/([^/]+)\.unity", path.removeprefix(WORLD_ROOT))
        if match:
            region, name = match.groups()
            base = "WorldC" if region == "bialystok-industrial-c" else f"World_{region}"
            if name in (base, base + "_High", base + "_Tile", base + "_High_Tile"):
                regions.add(region)
                continue
        raise ValueError(f"{source}: invalid region scene path {path!r}")
    if not regions:
        raise ValueError(f"{source}: no region scenes")
    return regions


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
    odbl.write_archive(assets, archive, expected_regions=navigation_region_roster(plan.logged_scenes))
    return archive.getvalue(), notices


def audio_bank_sha256() -> str:
    """SHA-256 of the GPS voice bank manifest (game/Assets/_Project/Audio/Voice/gps_manifest.json) -
    the bank version a release review must explicitly approve (audyt Astry pkt 3)."""
    return hashlib.sha256(AUDIO_MANIFEST.read_bytes()).hexdigest()


def verify_release_review(path: Path | None, plan: Plan, archive_sha: str) -> None:
    if path is None:
        raise ValueError("missing --odbl-review for this build (docs/12_DYSTRYBUCJA_PC.md §5)")
    try:
        review = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=odbl.unique_json_object)
    except ValueError as e:
        raise ValueError(f"{path}: invalid JSON: {e}") from e
    expected = {
        "contentSha256": plan.recorded_id["contentSha256"],
        "odblZipSha256": archive_sha,
        "mixedDataReviewed": True,
        "derivativeScopeReviewed": True,
        "freeUnrestrictedAccess": True,
        # Audyt Astry pkt 3: jawne pole przeglądu audio, domyślnie niezatwierdzone — brak/false blokuje release.
        # Praw do dźwięku tu nie rozstrzygamy; wymagamy tylko jawnej akceptacji tej wersji banku.
        "audioReviewed": True,
        "audioBankSha256": audio_bank_sha256(),
    }
    if not isinstance(review, dict) or any(
        key not in review or type(review[key]) is not type(value) or review[key] != value
        for key, value in expected.items()
    ):
        raise ValueError("release review does not confirm all conditions for this build, ZIP and audio bank")


def render_readme(plan: Plan, template: Path = README_TEMPLATE, today: date | None = None) -> str:
    text = template.read_text(encoding="utf-8-sig")
    values = {"name": plan.name, "version": plan.version, "sha": plan.sha,
              "date": (today or date.today()).isoformat(), "content": plan.content or "—",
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


def _validate_compresslevel(level: int) -> None:
    if not 0 <= level <= 9:
        raise PackageError(f"--compresslevel must be between 0 and 9 (got {level})")


def _zinfo(arcname: str, size: int, compresslevel: int) -> zipfile.ZipInfo:
    zi = zipfile.ZipInfo(arcname, ZIP_DATE)
    zi.compress_type = zipfile.ZIP_DEFLATED
    # ZipFile.open() takes the level from an explicit ZipInfo. The private
    # attribute also works on Python 3.10–3.12, before the public property.
    zi._compresslevel = compresslevel
    zi.external_attr = 0o644 << 16
    zi.create_system = 0          # MS-DOS: same bytes on every OS
    zi.file_size = size
    return zi


def package_output_dir(build_dir: Path, out_dir: Path) -> Path:
    out_dir = out_dir.resolve()
    if out_dir.is_relative_to(build_dir.resolve()):
        raise PackageError(f"--out-dir must be outside the build directory: {out_dir}")
    return out_dir


def _write_zip(plan: Plan, tmp: Path, extra: dict[str, bytes], compresslevel: int) -> list[dict]:
    root = plan.name
    sums: list[tuple[str, str]] = []
    entries: list[dict] = []
    remaining = plan.expected_files.copy()
    with zipfile.ZipFile(tmp, "w", allowZip64=True) as zf:
        items: list[tuple[str, Path | bytes]] = [
            (postbuild.BUILD_ID if rel.as_posix().casefold() == postbuild.BUILD_ID else rel.as_posix(),
             plan.build_dir / rel)
            for rel in plan.files
        ]
        items += list(extra.items())
        for arc, src in sorted(items, key=lambda t: t[0]):
            expected = remaining.pop(arc, None)
            protected = arc.startswith(f"{DATA_DIR}/") or (arc == postbuild.BUILD_ID and isinstance(src, Path))
            if expected is None and (protected or arc in plan.expected_files):
                raise PackageError(f"{arc}: unexpected entry for the planned build")
            if isinstance(src, Path):
                planned_size = expected[1] if expected is not None else src.stat().st_size
                zi = _zinfo(f"{root}/{arc}", planned_size, compresslevel)
                size = 0
                hasher = hashlib.sha256()
                with src.open("rb") as fin, zf.open(zi, "w", force_zip64=planned_size >= zipfile.ZIP64_LIMIT) as fout:
                    for chunk in iter(lambda: fin.read(1 << 20), b""):
                        size += len(chunk)
                        if expected is not None and size > planned_size:
                            raise PackageError(f"{arc}: size changed after package planning")
                        hasher.update(chunk)
                        fout.write(chunk)
                digest = hasher.hexdigest()
            else:
                size = len(src)
                zf.writestr(_zinfo(f"{root}/{arc}", size, compresslevel), src)
                digest = hashlib.sha256(src).hexdigest()
            if size == 0 and arc.casefold() == UNITY_PLAYER_DLL.casefold():
                raise PackageError(f"{arc}: empty file (0 bytes) while writing the package")
            if expected is not None and (digest, size) != expected:
                raise PackageError(f"{arc}: content or size changed after package planning")
            sums.append((digest, arc))
            entries.append({"path": arc, "bytes": size, "sha256": digest})
        if remaining:
            raise PackageError(f"{next(iter(remaining))}: missing entry for the planned build")
        listing = "".join(f"{d}  {a}\n" for d, a in sums).encode("ascii", "backslashreplace")
        zf.writestr(_zinfo(f"{root}/{SUMS_NAME}", len(listing), compresslevel), listing)
    return entries


def write_package(plan: Plan, out_dir: Path, extra: dict[str, bytes], compresslevel: int = 6) -> dict:
    _validate_compresslevel(compresslevel)
    out_dir = package_output_dir(plan.build_dir, out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)
    zip_name = f"{plan.name}.zip"
    sha_name = f"{zip_name}.sha256"
    manifest_name = f"{plan.name}.json"
    with tempfile.TemporaryDirectory(prefix=".kamion-package-", dir=out_dir) as work_dir:
        staging = Path(work_dir)
        tmp = staging / zip_name
        entries = _write_zip(plan, tmp, extra, compresslevel)
        zip_sha = _sha256_file(tmp)
        manifest = {
            "name": plan.name, "version": plan.version, "sha": plan.sha, "contentHash": plan.content, "dirty": plan.dirty,
            "low": plan.low, "regions": plan.regions, "development": plan.dev, "zip": zip_name,
            "zipSha256": zip_sha, "zipBytes": tmp.stat().st_size,
            "files": len(entries), "payloadBytes": sum(e["bytes"] for e in entries),
            "excluded": plan.excluded, "warnings": plan.warnings, "entries": entries,
        }
        (staging / sha_name).write_text(f"{zip_sha}  {zip_name}\n", encoding="ascii", newline="\n")
        (staging / manifest_name).write_text(json.dumps(manifest, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")

        # A ZIP replacement is atomic, but publishing the three related files needs a single writer.
        publication = out_dir / f".{plan.name}.publishing"
        try:
            publication.mkdir()
        except FileExistsError as e:
            raise PackageError(f"{zip_name}: publication already in progress ({publication}); retry after it finishes") from e
        try:
            sidecars = (sha_name, manifest_name)
            for name in sidecars:
                target = out_dir / name
                if target.exists():
                    shutil.copyfile(target, staging / f"previous-{name}")
            replaced = []
            try:
                for name in sidecars:
                    (staging / name).replace(out_dir / name)
                    replaced.append(name)
                # Commit last so publishing failures only require restoring the small sidecars.
                tmp.replace(out_dir / zip_name)
            except OSError:
                for name in reversed(replaced):
                    target = out_dir / name
                    backup = staging / f"previous-{name}"
                    if backup.exists():
                        backup.replace(target)
                    else:
                        target.unlink()
                raise
        finally:
            publication.rmdir()
    return manifest


def extras(plan: Plan, notices: str | None = None) -> dict[str, bytes]:
    if notices is None:
        notices = render_notices(offer=False)
    out = {
        NOTICES_NAME: notices.replace("\n", "\r\n").encode("utf-8-sig"),
        README_NAME: render_readme(plan).encode("utf-8-sig"),
    }
    if plan.build_id is not None:
        out[postbuild.BUILD_ID] = (json.dumps(plan.build_id, indent=1) + "\n").encode("utf-8")
    if COLLECT_LOGS.is_file():
        out[COLLECT_SCRIPT_NAME] = COLLECT_LOGS.read_bytes()
        # Review #134 P2-2: crash dumps are binary - the user name in them is not replaced; say so before the tester sends them.
        out[COLLECT_LAUNCHER_NAME] = ('@echo off\r\n'
                                  'echo Uwaga: zrzuty awarii (*.dmp) moga zawierac nazwe uzytkownika Windows - nie sa anonimizowane.\r\n'
                                  'echo Bez zrzutow: Zbierz-logi.cmd -NoCrashes\r\n'
                                  'powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0collect-logs.ps1" %*\r\n'
                                  'pause\r\n').encode("ascii")
    else:
        plan.warnings.append("scripts/collect-logs.ps1 missing - tester log collector not packed")
    return out


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("build_dir", type=Path, help="folder with Kamion.exe (artifacts/win/kamion-<ver>-<sha>...)")
    ap.add_argument("--out-dir", type=Path, default=REPO / "artifacts/dist",
                    help="output directory outside the build directory (default: artifacts/dist)")
    ap.add_argument("--version", help="override version (default: build.json / folder name / ProjectSettings)")
    ap.add_argument("--sha", help="override git sha (must agree with build-id.json when it records a revision)")
    ap.add_argument("--allow-dev", action="store_true", help="pack a Development build (testers only)")
    ap.add_argument("--allow-dirty", action="store_true", help="pack a build from a dirty checkout (testers only)")
    ap.add_argument("--release", action="store_true", help="public release: fail on dev/dirty and on open licence blockers")
    ap.add_argument("--odbl-review", type=Path, help="release review for these exact build, ODbL archive and audio bank hashes")
    ap.add_argument("--dry-run", action="store_true", help="print the plan, write nothing")
    ap.add_argument("--compresslevel", type=int, default=6, help="ZIP Deflate level from 0 to 9 (default: 6)")
    a = ap.parse_args(argv)
    try:
        _validate_compresslevel(a.compresslevel)
        if a.release and (a.allow_dev or a.allow_dirty):
            raise PackageError("--release cannot be combined with --allow-dev / --allow-dirty")
        out_dir = package_output_dir(a.build_dir, a.out_dir)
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
        ex = extras(plan, notices)
        if archive is not None:
            ex[ODBL_ZIP] = archive
        payload = sum((plan.build_dir / f).stat().st_size for f in plan.files)
        print(f"package  {plan.name}.zip  ({len(plan.files)} build files, {payload / 2**20:,.1f} MB before compression)")
        for e in plan.excluded:
            print(f"  exclude {e}")
        for k in sorted((*ex, SUMS_NAME)):
            print(f"  add     {k}")
        for w in plan.warnings:
            print(f"  WARNING {w}")
        if a.dry_run:
            return 0
        m = write_package(plan, out_dir, ex, a.compresslevel)
        print(f"ZIP    {out_dir / m['zip']}  {m['zipBytes'] / 2**20:,.1f} MB, {m['files']} files")
        print(f"SHA256 {m['zipSha256']}")
        return 0
    except PackageError as e:
        print(f"ERROR: {e}", file=sys.stderr)
        return e.code
    except OSError as e:
        detail = f"{Path(e.filename).as_posix()}: {e.strerror}" if e.filename else str(e)
        print(f"ERROR: {detail}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
