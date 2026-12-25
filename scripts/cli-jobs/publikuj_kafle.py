"""Windows, Python >= 3.12. All paths in the plan are logical manifest keys."""
import argparse
import ctypes
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import uuid

# 6d4badd71e + four fixes. A self-reported source label cannot prove provenance.
PIN = "a9adc3074f986ebaa9d446e25679eb0ca454030a7d796badb190e8a1b1d34b7b"
NAV = "game/Assets/_Project/UI/Resources/CabDisplay/Nav/"
RAW = Path("F:/kamion-archiwum/Data-raw")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def unique(pairs):
    result = dict(pairs)
    require(len(result) == len(pairs), "Powtórzone pole JSON")
    return result


def read(path, pin=None):
    data = path.read_bytes()
    if pin:
        require(hashlib.sha256(data).hexdigest() == pin, "Obca seria / SHA manifest.json")
    return json.loads(data, object_pairs_hook=unique)


def check_path(path):
    # lstat also catches dangling links. Reject redirects below the physical base.
    for p in (*reversed(path.parents), path):
        try:
            s = p.lstat()
        except FileNotFoundError:
            return
        require(not s.st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT, f"Link {p}")
        if not stat.S_ISDIR(s.st_mode):
            require(p == path and stat.S_ISREG(s.st_mode) and s.st_nlink == 1, f"Link/pliki {p}")


def digest(path):
    check_path(path)
    try:
        with path.open("rb") as f:
            return hashlib.file_digest(f, "sha256").hexdigest()
    except FileNotFoundError:
        return None


def verify(path, expected):
    require(digest(path) == expected, f"SHA {path}")


def layout(root):
    check_path(root / "Data")
    raw = root / "Data/raw"
    if raw.is_junction():
        raw = raw.resolve(strict=True)
        require(raw == RAW, f"Obcy junction {raw}")
    check_path(raw)
    print("Data/raw ->", raw)
    return raw


def target(root, raw, key):
    return raw / key[9:] if key.startswith("Data/raw/") else root / key


def validate(tile, key):
    require(re.fullmatch("[a-z0-9-]+", tile), "Kafel")
    if key in (NAV + tile + "_route.bytes", f"Data/Regions/{tile}/route_start.json"):
        return
    require(key.startswith((f"Data/Regions/{tile}/generated/", f"Data/raw/derived/{tile}/"))
            and not key.lower().endswith(".meta")
            and all(re.fullmatch(r"[a-zA-Z0-9_-][a-zA-Z0-9_.-]*", part)
                    and not part.endswith(".") and not Path(part).is_reserved()
                    for part in key.split("/")), f"Ścieżka {key}")


def inventory(row, side):
    t = row["tile"]
    data, nav = row[side], row["nav_" + side]
    require(data and set(nav) == {NAV + t + "_route.bytes", f"Data/Regions/{t}/route_start.json"}
            and not data.keys() & nav.keys(), f"Spis {t}")
    return data | nav


def plan(args):
    bundle = args.bundle.resolve(strict=True)
    rows = read(bundle / "manifest.json", PIN)
    base = {r["tile"]: r for r in rows}
    require(len(base) == len(rows) == 31, "Niepełny zestaw")
    sources = dict.fromkeys(base, bundle / "trial")
    replaced = {}
    for spec in args.replace:
        t, sep, folder = spec.partition("=")
        require(sep and folder and t in base and t not in replaced, "Replace")
        directory = Path(folder).resolve(strict=True)
        doc = read(directory / "manifest.json")
        row, = doc if isinstance(doc, list) else [doc]
        require(row["tile"] == t and inventory(row, "before") == inventory(base[t], "before")
                and inventory(base[t], "after").keys() <= inventory(row, "after").keys(),
                f"Niezgodny Replace {t}")
        base[t] = row
        sources[t] = directory / "trial"
        replaced[t] = str(directory)

    accepts = {t for group in args.accept for t in group.split(",")}
    blocks, files = {}, []
    for t, row in base.items():
        require(row["state"] in ("PASS", "BLOCK"), f"Stan {t}")
        if row["state"] == "BLOCK":
            require(row["reason"].strip(), f"Brak powodu {t}")
            blocks[t] = row["reason"]
            print("BLOCK", t, row["reason"])
        old, new = inventory(row, "before"), inventory(row, "after")
        require(old.keys() <= new.keys(), f"Usunięcia {t}")
        for key, sha in new.items():
            files.append([t, key, old.get(key), sha])
    require(accepts <= blocks.keys(), "Nieznany Accept")
    return dict(pin=PIN, files=files, sources={t: str(p) for t, p in sources.items()},
                replacements=replaced, blocks=blocks, accepted=sorted(accepts),
                reason=args.reason, id=uuid.uuid4().hex)


def idle():
    # Report PIDs only. Command lines can contain credentials.
    command = r"""
    $ErrorActionPreference='Stop'
    Get-CimInstance Win32_Process | Where-Object {
        $_.ProcessId -ne $PID -and ($_.Name -eq 'Unity.exe' -or
        ($_.Name -match '^(python(w|3[.0-9]*)?|pwsh|powershell|cmd|uv)\.exe$' -and
         $_.CommandLine -match '(?i)\b(build_world|import-region|import_world)\b'))
    } | ForEach-Object ProcessId
    """
    ids = subprocess.check_output(["pwsh", "-NoProfile", "-Command", command])
    require(not ids.strip(), f"Aktywne procesy PID {ids.split()}")


def extras(root, raw, tiles, keys):
    for t in tiles:
        for folder in (raw / "derived" / t, root / "Data/Regions" / t / "generated"):
            check_path(folder)
            if not folder.exists():
                continue
            def fail(error):
                raise error
            for parent, dirs, names in folder.walk(on_error=fail):
                for name in dirs + names:
                    path = parent / name
                    check_path(path)
                    if name in names and path not in keys:
                        print("EXTRA", path)


def space(cost):
    for drive, need in cost.items():
        free = shutil.disk_usage(drive).free
        print("Dysk", drive, "wymagane B", need, "wolne B", free)
        require(free >= need, f"Brak miejsca {drive}")
