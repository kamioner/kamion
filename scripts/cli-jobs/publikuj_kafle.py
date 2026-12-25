"""Windows, Python >= 3.13. All paths in the plan are logical manifest keys."""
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
                    and not part.endswith(".") and not os.path.isreserved(part)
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


def record(path, value):
    tmp = path.with_suffix(".tmp")
    check_path(tmp)
    with tmp.open("w", encoding="utf8") as f:
        json.dump(value, f, ensure_ascii=False)
        f.flush()
        os.fsync(f.fileno())
    tmp.replace(path)


def seal(doc):
    return hashlib.sha256(json.dumps(doc, sort_keys=True).encode()).hexdigest()


def preserve(path, archive, expected, token):
    if not archive.exists():
        install(path, archive, None, expected, token)
    verify(archive, expected)
    verify(path, expected)
    path.unlink()
    verify(path, None)


def install(source, dest, before, after, token):
    dest.parent.mkdir(parents=True, exist_ok=True)
    tmp = dest.with_name(f".{token}.tmp")
    check_path(tmp)
    with source.open("rb") as src, tmp.open("wb") as out:
        shutil.copyfileobj(src, out)
        out.flush()
        os.fsync(out.fileno())
    verify(tmp, after)
    verify(dest, before)
    if before is None:
        tmp.rename(dest)  # Windows refuses to overwrite a newly appeared file
    else:
        tmp.replace(dest)
    verify(dest, after)


def run(args):
    root = args.root.resolve(strict=True)
    raw = layout(root)
    journal = Path(os.path.abspath(args.journal))
    check_path(journal)
    require(not any(journal.is_relative_to(p) for p in (raw, root/"Data", root/"game")),
            "Kopia w celu")
    manifest = journal / "plan.json"
    state = journal / "state.json"
    recovery = args.resume or args.rollback
    if recovery:
        check_path(manifest)
        check_path(state)
        doc = read(manifest)
        require(doc.pop("checksum") == seal(doc), "Uszkodzony plan")
        require(doc["root"] == str(root) and doc["raw"] == str(raw) and doc["pin"] == PIN
                and re.fullmatch("[a-f0-9]{32}", doc["id"]), "Obcy plan")
        status = read(state) if state.exists() else {"phase": "backup", "index": -1}
        require(args.rollback or status["phase"] in ("backup", "apply", "done"),
                "Trwa cofanie")
    else:
        require(args.bundle and not journal.exists(), "Podaj Bundle i nowy Journal")
        doc = plan(args)
        doc.update(root=str(root), raw=str(raw))
        status = {"phase": "backup", "index": -1}
    ready = status["phase"] != "backup"
    limit = status["index"]
    token = doc["id"]
    # WORKING_VALUE: journal metadata and filesystem allocation margin.
    cost = {journal.anchor: 16 * 1024**2}
    partial = None
    changes, keys = [], set()
    added = nav = size = backup_size = 0
    for tile, key, old, new in doc["files"]:
        validate(tile, key)
        for sha in [new] + ([old] if old is not None else []):
            require(re.fullmatch("[a-f0-9]{64}", sha), f"SHA {key}")
        dst = target(root, raw, key)
        src = Path(doc["sources"][tile]) / key
        saved = journal / "backup" / key
        require(dst not in keys, f"Duplikat {key}")
        keys.add(dst)
        if not args.rollback:
            verify(src, new)
        current = digest(dst)
        started = ready and len(changes) <= limit
        require(current == old or (started and current == new), f"SHA celu {dst}")
        if old == new:
            continue
        if ready and old and not (status["phase"] == "rolled_back" and limit == -1):
            verify(saved, old)
        if old and not ready and not args.rollback:
            backup_size += dst.stat().st_size
            cost[journal.anchor] += dst.stat().st_size + 4096
        if not args.rollback:
            size += src.stat().st_size
        desired = old if args.rollback else new
        if current != desired:
            incoming = (saved if args.rollback and old else src)
            length = incoming.stat().st_size if desired else dst.stat().st_size
            drive = dst.anchor if desired else journal.anchor
            cost[drive] = cost.get(drive, 0) + length + 4096
        changes.append((src, dst, saved, old, new, current))
        added += old is None
        nav += key.startswith(NAV) or key.endswith("/route_start.json")

    # A kill inside copy can leave exactly one sibling of the last intended file.
    if "intent" in status:
        last = changes[status["intent"]][1].with_name(f".{token}.tmp")
        sha = digest(last)
        if sha:
            partial = (last, journal / "partial" / sha, sha)
            cost[journal.anchor] += last.stat().st_size + 4096
    extras(root, raw, doc["sources"], keys)
    print(f"Pliki={len(keys)} zmiany={len(changes)} nowe={added} nav={nav} "
          f"zestaw_B={size} kopia_B={backup_size}")
    space(cost)
    idle()
    missing = doc["blocks"].keys() - set(doc["accepted"])
    if not args.rollback:
        require(not missing, f"BLOCK bez Accept: {sorted(missing)}")
        require(not doc["accepted"] or doc["reason"].strip(), "Brak Reason")
    if not args.go:
        print("DRY RUN")
        return

    if not recovery:
        journal.mkdir(parents=True)
        record(manifest, dict(doc, checksum=seal(doc)))
    if partial:
        preserve(*partial, token)
    if not ready:
        if args.rollback:
            record(state, dict(phase="rolled_back", index=-1))
            return
        for _, dst, saved, old, _, _ in changes:
            if old:
                if not saved.exists():
                    install(dst, saved, None, old, token)
                verify(saved, old)
        idle()
        record(state, dict(phase="apply", index=-1))

    for i, (src, dst, saved, old, new, current) in enumerate(changes):
        desired = old if args.rollback else new
        if current == desired:
            continue
        if not args.rollback:
            limit = max(i, limit)
        record(state, dict(phase="rollback" if args.rollback else "apply", index=limit, intent=i))
        if desired is None:
            # Preserve even a newly added file before removing it during rollback.
            preserve(dst, journal / "added" / str(i), new, token)
        else:
            install(saved if args.rollback else src, dst, current, desired, token)
    record(state, dict(phase="rolled_back" if args.rollback else "done", index=limit))
    print("OK", journal)


def main():
    parser = argparse.ArgumentParser(allow_abbrev=False)
    for name in ("root", "journal", "bundle"):
        parser.add_argument("--" + name, type=Path, required=name != "bundle")
    for name in ("accept", "replace"):
        parser.add_argument("--" + name, action="append", default=[])
    parser.add_argument("--reason", default="")
    parser.add_argument("--go", action="store_true")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--resume", action="store_true")
    mode.add_argument("--rollback", action="store_true")
    args = parser.parse_args()
    if args.go:
        kernel = ctypes.WinDLL("kernel32", use_last_error=True)
        kernel.CreateMutexW.restype = ctypes.c_void_p
        mutex = kernel.CreateMutexW(None, True, r"Global\KamionPublishS25")
        require(mutex and ctypes.get_last_error() != 183, "Blokada publikacji")
    try:
        run(args)
    finally:
        if args.go:
            kernel.ReleaseMutex(ctypes.c_void_p(mutex))
            kernel.CloseHandle(ctypes.c_void_p(mutex))


if __name__ == "__main__":
    main()

