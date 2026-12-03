#!/usr/bin/env python3
"""Post-build step of the Windows player (ADR 0276): content hash of the player data + region launchers.

    python scripts/postbuild-windows.py artifacts/win/kamion-0.1.0-<sha>-regions --log artifacts/logs/build-win-<ts>.log --git-sha <sha>
    python scripts/postbuild-windows.py <build dir> --check        # recompute, compare with build-id.json (exit 1 on mismatch)

Called by scripts/build-windows.ps1 after a successful build; prints one JSON object (summary) on stdout.

Why: Kamion.exe is the Unity launcher stub - the same bytes in every build (INTEGRATION-2026-11-15-int-pc-s23 §8), so
Kamion.exe.sha256 does not identify a build. The content of the build is Kamion_Data/ (scenes, resources, managed code
under Mono, il2cpp metadata under IL2CPP).

Content hash (schema kamion/build-id/1):
  manifest = one line "<sha256 hex>  <path>\\n" per file under Kamion_Data/ (path relative to the build folder, POSIX
             separators, sorted by its UTF-8 bytes), without *.pdb and *_DoNotShip / *_ButDontShipItWithYourGame
             folders (the same files package-windows.py leaves out of the zip);
  contentSha256 = SHA-256 of the manifest text (UTF-8); contentHash = its first 12 hex digits.
Order (the hash never contains itself): the git sha is baked into Kamion_Data before the build (BuildInfoWriter,
Resources/build_info.json); after the build this script hashes Kamion_Data and writes build-id.json NEXT TO the exe
(outside Kamion_Data); the player reads it once at start (Game.Core.BuildInfo.ReadContentHash) and shows
"<ver> (<sha>) · dane <contentHash>" in the menu, the "Informacje" screen, the diagnostics overlay and the [BOOT] log.
Two builds of one commit normally get different hashes (build_info.json carries the build time) - the hash names one
build, it is not a reproducibility proof.

Launchers: Kamion-okno.cmd (menu in a resizable 1600x900 window) and Kamion-<region>.cmd for every region whose Low
scene is in the build. The final "[BUILD] Windows x64 -> ... scenes=[...]" list (after -RegionsAllowMissing) is stored
as scenePaths in build-id.json after matching the requested and successful output paths to this player.
A log-free retry can reuse that list when the full data hash still matches. A region launcher passes only
-scene <region id> (GameBootstrap: region id or alias -> the region scene of the active tier) and no -screen-* argument:
the screen mode comes from the PC settings file, else from PlayerSettings (borderless full screen at the native
resolution, resizable window, Alt+Enter switches; ProjectSetup.ApplyStandaloneWindowSettings).
Kamion-korytarz.cmd (-scene knyszyn -stream 1) only when knyszyn, knyszyn-s and the tile scene World_knyszyn-s_Tile are
in the build; Direct3D 11 is the default API (ADR 0291), Kamion-d3d12.cmd and Kamion-korytarz-d3d12.cmd are the opt-in
-force-d3d12 starts (comparisons, testers asked to try D3D12; JAK-GRAC-PC 1.6).
Standard library only (Python >= 3.10).
"""
from __future__ import annotations

import argparse
import fnmatch
import hashlib
import json
import re
import sys
from pathlib import Path

SCHEMA = "kamion/build-id/1"
DATA_DIR = "Kamion_Data"            # Unity: <ProductName>_Data next to Kamion.exe
EXE_NAME = "Kamion.exe"
BUILD_ID = "build-id.json"          # Game.Core.BuildInfo.BuildIdFileName - ships with the player
ODBL_ASSETS = "odbl-assets"         # private snapshot written from BuildReport by BuildCommands
ODBL_PLAYER_HASH = ".player-content-sha256"
MANIFEST = "Kamion_Data.sha256"     # full manifest, build metadata (not shipped: the zip has SHA256SUMS.txt)
SHORT = 12                          # Game.Core.BuildInfo.ContentHashLength
# Only Kamion-okno.cmd forces a mode: a 1600x900 window, resizable (PlayerSettings.resizableWindow), Alt+Enter switches
# to full screen. Any -screen-* / -window-mode argument makes the game skip the screen mode of the settings file
# (StartupDisplayPolicy), so the region and corridor launchers pass none.
WINDOW_ARGS = "-screen-fullscreen 0 -screen-width 1600 -screen-height 900"
WINDOW_LAUNCHER = "Kamion-okno.cmd"
# Continuous drive on the streamed corridor (ADR 0273 §7, int-stream-s23): start in knyszyn, the neighbour tiles stream
# in (-stream 1); screen mode as for the region launchers (settings file, else borderless full screen).
# Written only when knyszyn and its corridor neighbour knyszyn-s are in the build.
CORRIDOR_LAUNCHER = "Kamion-korytarz.cmd"
CORRIDOR_NEEDS = ("knyszyn", "knyszyn-s")
CORRIDOR_TEXT = '@echo off\r\nstart "" "%~dp0Kamion.exe" -scene knyszyn -stream 1 %*\r\n'
EXCLUDED_DIR_GLOBS = ("*_DoNotShip", "*_ButDontShipItWithYourGame")
EXCLUDED_FILE_GLOBS = ("*.pdb",)
REGION_ID_RE = re.compile(r"^[a-z0-9][a-z0-9-]{0,63}$")   # catalog ids; anything else never reaches a .cmd line
SCENES_RE = re.compile(
    r"^\[BUILD\] Windows x64 (?:→|->) (?P<output>.+?) "
    r"\(development=(?:True|False), worldHigh=(?:True|False)\) scenes=\[(?P<scenes>[^\]\r\n]*)\]",
    re.MULTILINE,
)
RESULT_RE = re.compile(r"^BUILD_RESULT: (?P<result>[^\r\n]*)", re.MULTILINE)
REGION_SCENE_RE = re.compile(r"^Assets/_Generated/World/(?P<id>[^/]+)/(?P<scene>WorldC|World_[^/]+)\.unity$")
# The corridor streams the neighbour's tile scene (World_<id>_Tile, ADR 0235; WorldStreamer keeps a seam closed when the
# tile scene is not in the build), so with a build log the corridor launcher also needs these Low tile scenes.
CORRIDOR_TILES = ("knyszyn-s",)
TILE_SCENE_RE = re.compile(r"^Assets/_Generated/World/(?P<id>[^/]+)/(?P<scene>WorldC_Tile|World_[^/]+_Tile)\.unity$")
# Direct3D 11 is the default Windows API since ADR 0291 (owner decision 18.11.2026, GTX 1070 A/B in artifacts/d3d-ab/:
# D3D11 171-190 fps uncapped vs D3D12 153-157, less memory, 0 exit crashes on both). Direct3D 12 stays in the build as the
# second API; these launchers start it with Unity's -force-d3d12 (an engine argument, not a -screen-* one: the screen mode
# of the settings file still applies, and on D3D12 exclusive full screen still falls back to borderless -
# ExclusiveFullscreenPolicy, crash-diag-s23).
D3D12_ARG = "-force-d3d12"
D3D12_LAUNCHER = "Kamion-d3d12.cmd"
CORRIDOR_D3D12_LAUNCHER = "Kamion-korytarz-d3d12.cmd"
# Launcher names that a region id must never overwrite (a region "okno" / "korytarz" / "d3d12" would clash).
RESERVED_LAUNCHERS = (WINDOW_LAUNCHER, CORRIDOR_LAUNCHER, D3D12_LAUNCHER, CORRIDOR_D3D12_LAUNCHER)


class PostBuildError(Exception):
    pass


def _excluded(rel_parts: tuple[str, ...]) -> bool:
    if any(fnmatch.fnmatchcase(p, g) for p in rel_parts[:-1] for g in EXCLUDED_DIR_GLOBS):
        return True
    return any(fnmatch.fnmatchcase(rel_parts[-1].lower(), g) for g in EXCLUDED_FILE_GLOBS)


def _sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def data_manifest(build_dir: Path, scope: str = DATA_DIR) -> list[tuple[str, str, int]]:
    """(path, sha256, bytes) of every hashed file in the scope, sorted by the UTF-8 bytes of the path."""
    data = build_dir / scope
    if not data.is_dir():
        raise PostBuildError(f"{scope}/ missing in {build_dir}")
    out = []
    for p in data.rglob("*"):
        if p.is_symlink() or not p.is_file():
            continue
        rel = p.relative_to(build_dir)
        if _excluded(rel.parts):
            continue
        out.append((rel.as_posix(), _sha256(p), p.stat().st_size))
    out.sort(key=lambda e: e[0].encode("utf-8"))
    if not out:
        raise PostBuildError(f"{scope}/ in {build_dir} has no files")
    return out


def manifest_text(entries: list[tuple[str, str, int]]) -> str:
    return "".join(f"{sha}  {path}\n" for path, sha, _ in entries)


def content_sha256(entries: list[tuple[str, str, int]]) -> str:
    return hashlib.sha256(manifest_text(entries).encode("utf-8")).hexdigest()


def build_id(entries: list[tuple[str, str, int]], git_sha: str | None) -> dict:
    full = content_sha256(entries)
    return {
        "schema": SCHEMA,
        "gitSha": git_sha or "",
        "contentHash": full[:SHORT],
        "contentSha256": full,
        "contentFiles": len(entries),
        "contentBytes": sum(e[2] for e in entries),
        "scope": f"{DATA_DIR}/ (sha256 manifest, sorted; *.pdb and *_DoNotShip excluded)",
    }


def read_build_id(build_dir: Path) -> dict | None:
    p = build_dir / BUILD_ID
    if not p.is_file():
        return None
    try:
        doc = json.loads(p.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError) as e:
        raise PostBuildError(f"{BUILD_ID} unreadable: {e}")
    if not isinstance(doc, dict):
        raise PostBuildError(f"{BUILD_ID}: expected a JSON object")
    if doc.get("schema") != SCHEMA or not re.fullmatch(r"[0-9a-f]{%d}" % SHORT, str(doc.get("contentHash", ""))):
        raise PostBuildError(f"{BUILD_ID}: schema {doc.get('schema')!r} / contentHash {doc.get('contentHash')!r} not {SCHEMA}")
    return doc


def snapshot_matches_player(build_dir: Path, content_sha: str) -> bool:
    stamp = build_dir / ODBL_ASSETS / ODBL_PLAYER_HASH
    return stamp.is_file() and stamp.read_bytes().strip() == content_sha.encode("ascii")


def write_build_id(build_dir: Path, entries: list[tuple[str, str, int]], git_sha: str | None,
                   scenes: list[str] | None = None) -> dict:
    doc = build_id(entries, git_sha)
    if scenes is not None:
        doc["scenePaths"] = scenes
    if snapshot_matches_player(build_dir, doc["contentSha256"]):
        doc["odblAssetsSha256"] = content_sha256(data_manifest(build_dir, ODBL_ASSETS))
    elif (build_dir / ODBL_ASSETS).is_dir():
        print("WARNING: ODbL snapshot has no matching player content hash; rebuild for public release", file=sys.stderr)
    (build_dir / BUILD_ID).write_text(json.dumps(doc, indent=1) + "\n", encoding="utf-8", newline="\n")
    (build_dir / MANIFEST).write_text(manifest_text(entries), encoding="utf-8", newline="\n")
    return doc


# ---------------------------------------------------------------- regions / launchers

def valid_scene_paths(scenes: object) -> bool:
    return isinstance(scenes, list) and all(
        isinstance(s, str) and s.startswith("Assets/") and s.endswith(".unity") for s in scenes
    )


def scenes_from_log(log_text: str, *, expected_exe: Path | None = None) -> list[str]:
    """Read the last Windows scene list. Require a matching successful result when binding it to a player."""
    attempts = list(SCENES_RE.finditer(log_text))
    if not attempts:
        raise PostBuildError("no '[BUILD] Windows x64 ... scenes=[...]' line in the build log")
    attempt = attempts[-1]
    if expected_exe is not None:
        results = list(RESULT_RE.finditer(log_text, attempt.end()))
        if len(results) != 1:
            raise PostBuildError("expected one BUILD_RESULT after the last Windows scene list")
        status, _, output = results[0]["result"].partition(" output=")
        if status.split(maxsplit=1)[:1] != ["Succeeded"] or not output:
            raise PostBuildError("the last Windows build did not report a successful output")
        expected = expected_exe.resolve()
        for label, path in (("Windows scene list", attempt["output"]), ("BUILD_RESULT", output)):
            exe = Path(path)
            if not exe.is_absolute() or exe.resolve() != expected:
                raise PostBuildError(f"{label} output {path!r} does not match {expected}")
    scenes = [s.strip() for s in attempt["scenes"].split(",") if s.strip()]
    if not scenes or not valid_scene_paths(scenes):
        raise PostBuildError("invalid scene paths in the Windows build log")
    return scenes


def regions_from_scenes(scenes: list[str]) -> list[str]:
    """Region ids whose Low scene is in the build, in build order."""
    ids: list[str] = []
    for scene in scenes:
        m = REGION_SCENE_RE.match(scene)
        if not m:
            continue
        rid, name = m.group("id"), m.group("scene")
        if name.endswith("_High") or (name != "WorldC" and name != f"World_{rid}"):
            continue
        if rid not in ids:
            ids.append(rid)
    return ids


def regions_from_log(log_text: str) -> list[str]:
    return regions_from_scenes(scenes_from_log(log_text))


def tile_regions_from_scenes(scenes: list[str]) -> list[str]:
    """Region ids whose Low streamed tile scene (World_<id>_Tile / WorldC_Tile, ADR 0235) is in the build."""
    ids: list[str] = []
    for scene in scenes:
        m = TILE_SCENE_RE.match(scene)
        if not m:
            continue
        rid, name = m.group("id"), m.group("scene")
        if name in ("WorldC_Tile", f"World_{rid}_Tile") and rid not in ids:
            ids.append(rid)
    return ids


def tile_regions_from_log(log_text: str) -> list[str]:
    return tile_regions_from_scenes(scenes_from_log(log_text))


def launcher_text(extra_args: str = "", windowed: bool = False) -> str:
    args = " ".join(a for a in (WINDOW_ARGS if windowed else "", extra_args) if a)
    lead = f" {args}" if args else ""
    return f'@echo off\r\nstart "" "%~dp0{EXE_NAME}"{lead} %*\r\n'


def launcher_name(region_id: str) -> str:
    return f"Kamion-{region_id}.cmd"


def corridor_d3d12_text() -> str:
    return CORRIDOR_TEXT.replace(" %*", f" {D3D12_ARG} %*", 1)


def corridor_ready(regions: list[str], tiles: list[str] | None) -> bool:
    """knyszyn + knyszyn-s in the build and (when the tile list is known) the tile scene of knyszyn-s too."""
    if not all(r in regions for r in CORRIDOR_NEEDS):
        return False
    return tiles is None or all(t in tiles for t in CORRIDOR_TILES)


def write_launchers(build_dir: Path, regions: list[str], tiles: list[str] | None = None) -> tuple[list[str], list[str]]:
    """Kamion-okno.cmd, Kamion-d3d12.cmd, Kamion-<id>.cmd per region and, when the corridor can stream
    (corridor_ready), Kamion-korytarz.cmd + Kamion-korytarz-d3d12.cmd. tiles = regions with a Low tile scene in the
    build (tile_regions_from_log); None = unknown (no gate on tiles). Returns (written names, skipped ids)."""
    written, skipped = [], []
    (build_dir / WINDOW_LAUNCHER).write_bytes(launcher_text(windowed=True).encode("ascii"))
    written.append(WINDOW_LAUNCHER)
    (build_dir / D3D12_LAUNCHER).write_bytes(launcher_text(D3D12_ARG).encode("ascii"))
    written.append(D3D12_LAUNCHER)
    for rid in regions:
        if not REGION_ID_RE.match(rid) or launcher_name(rid) in RESERVED_LAUNCHERS:
            skipped.append(rid)
            continue
        (build_dir / launcher_name(rid)).write_bytes(launcher_text(f"-scene {rid}").encode("ascii"))
        written.append(launcher_name(rid))
    if corridor_ready(regions, tiles):
        (build_dir / CORRIDOR_LAUNCHER).write_bytes(CORRIDOR_TEXT.encode("ascii"))
        (build_dir / CORRIDOR_D3D12_LAUNCHER).write_bytes(corridor_d3d12_text().encode("ascii"))
        written += [CORRIDOR_LAUNCHER, CORRIDOR_D3D12_LAUNCHER]
    return written, skipped


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("build_dir", type=Path)
    ap.add_argument("--log", type=Path, help="Unity build log (scene paths and region launchers)")
    ap.add_argument("--git-sha", help="git sha of the build (written to build-id.json)")
    ap.add_argument("--check", action="store_true", help="recompute and compare with build-id.json; write nothing")
    a = ap.parse_args(argv)
    try:
        b = a.build_dir.resolve()
        entries = data_manifest(b)
        if a.check:
            doc = read_build_id(b)
            if doc is None:
                raise PostBuildError(f"{BUILD_ID} missing in {b}")
            now = build_id(entries, doc.get("gitSha"))
            ok = (now["contentSha256"] == doc.get("contentSha256")
                  and now["contentHash"] == doc["contentHash"])
            print(json.dumps({"ok": ok, "contentHash": now["contentHash"], "recorded": doc["contentHash"],
                              "gitSha": doc.get("gitSha")}))
            return 0 if ok else 1
        scenes = None
        git_sha = a.git_sha
        if a.log:
            scenes = scenes_from_log(a.log.read_text(encoding="utf-8-sig", errors="replace"), expected_exe=b / EXE_NAME)
        else:
            try:
                recorded = read_build_id(b)
            except PostBuildError as e:
                print(f"WARNING: {e}; rebuilding identity without recorded scenes", file=sys.stderr)
                recorded = None
            if recorded is not None and recorded.get("contentSha256") == content_sha256(entries):
                if valid_scene_paths(recorded.get("scenePaths")):
                    scenes = recorded["scenePaths"]
                if git_sha is None:
                    git_sha = recorded.get("gitSha")
        doc = write_build_id(b, entries, git_sha, scenes)
        regions = regions_from_scenes(scenes or [])
        tiles = tile_regions_from_scenes(scenes or [])
        written, skipped = write_launchers(b, regions, tiles)
        if all(r in regions for r in CORRIDOR_NEEDS) and CORRIDOR_LAUNCHER not in written:
            print(f"WARNING: {CORRIDOR_LAUNCHER} not written - tile scene of {', '.join(CORRIDOR_TILES)} not in the build "
                  "(reimport with scripts/import-region.ps1, ADR 0235)", file=sys.stderr)
        print(json.dumps({**doc, "regionIds": regions, "tileRegionIds": tiles, "launchers": written,
                          "skippedRegionIds": skipped}))
        return 0
    except (PostBuildError, OSError) as e:
        print(f"ERROR: {e}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
