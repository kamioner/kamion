import csv
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path.cwd()
CENTRAL = Path("C:/Users/matma/Documents/Claude/kamion")
EVIDENCE = CENTRAL / "artifacts/build12-s25/integration-seamfix"
BEFORE = CENTRAL / "artifacts/build12-s25/integration-seamz"
OUT = ROOT / "artifacts/codex-build12-integ4-s25"
RUN = CENTRAL / "artifacts/codex-redo-runner-s25/runs/build12-seamfix"
OLD = RUN.parent / "build12-redo2"
BACKUP = Path("D:/kamion-backup/derived-pre-seamfix")
BASE = "a9ceb93d4cf34b9230e4591820bb11def192c2c2"
NAV = "game/Assets/_Project/UI/Resources/CabDisplay/Nav"
DERIVED = Path("Data/raw/derived")
LANES = {i: Path(f"E:/kamion-wt/redo-build12-seamfix-{i}") for i in (1, 2)}


def git(repo, *args):
    return subprocess.check_output(
        ["git", "-C", str(repo), *args], env=dict(os.environ, GIT_OPTIONAL_LOCKS="0")
    )


def paths(raw):
    return [p for p in raw.decode().split("\0") if p]


def csv_rows(path):
    with path.open(newline="", encoding="utf-8-sig") as src:
        return list(csv.DictReader(src))


def save(name, rows):
    if not rows:
        return
    with (EVIDENCE / name).open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


def sha(path):
    if path.is_file():
        with path.open("rb") as file:
            return hashlib.file_digest(file, "sha256").hexdigest()
    return ""


def blob_sha(repo, spec):
    return hashlib.sha256(git(repo, "show", spec)).hexdigest()


def manifest_entries(world):
    for chunk in world["chunks"]:
        yield chunk
        yield chunk["low"]
        yield chunk["instances"]
    yield from (e for e in world["far_field"].values() if "file" in e)


def ownership():
    plan = json.loads((RUN / "plan.json").read_bytes())
    assert plan["revision"] == BASE
    progress = csv_rows(RUN / "progress.csv")
    owners = {r["tile"]: int(r["lane"]) for r in progress}
    assert len(owners) == len(progress) == 3
    assert owners == {r["tile"]: r["lane"] for r in plan["rows"]}
    assert set(owners) == {r["tile"] for r in csv_rows(
        CENTRAL / "artifacts/codex-build12-seamfix-s25/queue-runner.csv")}
    assert set(owners) == {p.stem for p in (RUN / "tiles").glob("*.published")}
    assert all(r["status"] == "published" for r in progress)
    return owners


def branch(owners):
    rows = []
    for tile, number in owners.items():
        lane = LANES[number]
        print(tile, git(lane, "rev-parse", "HEAD").decode().strip())
        scope = (f"Data/Regions/{tile}", f":(glob){NAV}/{tile}*.bytes", f":(glob){NAV}/{tile}*.bytes.meta")
        delta = set(paths(git(lane, "diff", "--name-only", "-z", BASE, "--", *scope)))
        output = ("--exclude-standard", "-z", "--", *scope)
        untracked = set(paths(git(lane, "ls-files", "-o", *output)))
        ignored = set(paths(git(lane, "ls-files", "-o", "-i", *output)))
        tracked = set(paths(git(lane, "ls-files", "-z", "--", *scope)))
        local_tracked = set(paths(git(ROOT, "ls-files", "-z", "--", *scope)))
        print("delta", len(delta), "untracked", len(untracked), "ignored", len(ignored), "tracked", len(tracked))
        for name in sorted(delta | untracked | ignored | tracked | local_tracked):
            source, target = lane / name, ROOT / name
            lane_hash, local_hash = sha(source), sha(target)
            state = "match" if lane_hash == local_hash else "review"
            if state == "review" and source.suffix in {".json", ".yaml", ".meta", ".md", ".csv"}:
                if source.is_file() and target.is_file() and source.read_bytes().replace(b"\r\n", b"\n") == target.read_bytes().replace(b"\r\n", b"\n"):
                    state = "eol-only"
            if state == "review" and name not in delta | untracked | ignored:
                state = "integration-only"
            rows.append(dict(tile=tile, lane=number, path=name, changed=name in delta,
                             untracked=name in untracked, ignored=name in ignored, lane_sha=lane_hash,
                             integration_sha=local_hash, result=state))
    save("branch-files.csv", rows)
    for row in rows:
        if row["changed"] or row["result"] == "review":
            print(row)
    return any(r["result"] == "review" for r in rows)

def products(owners):
    rows, auxiliary, retained = [], [], []
    for tile, number in owners.items():
        lane = LANES[number]
        manifest = lane / f"Data/Regions/{tile}/generated/world_manifest.json"
        world = json.loads(manifest.read_bytes())
        assert world["region"] == tile
        expected_paths = set()
        manifest_sha = sha(manifest)
        for entry in manifest_entries(world):
            path = Path(entry["file"])
            assert path.parts[:4] == (*DERIVED.parts, tile)
            expected_paths.add(path)
            published = CENTRAL / path
            size = published.stat().st_size if published.is_file() else -1
            actual = sha(published)
            previous = sha(BACKUP.joinpath(*path.parts[3:]))
            rows.append(dict(tile=tile, lane=number, path=path.as_posix(), lane_manifest_sha=manifest_sha,
                             expected_sha=entry["sha256"], published_sha=actual, before_sha=previous, bytes=size,
                             match=actual == entry["sha256"] and size == entry.get("bytes", size)))
        tile_path = DERIVED / tile
        local_files = {p.relative_to(lane) for p in (lane / tile_path).rglob("*") if p.is_file()}
        for path in sorted(local_files - expected_paths):
            expected, actual = sha(lane / path), sha(CENTRAL / path)
            previous = sha(BACKUP.joinpath(*path.parts[3:]))
            auxiliary.append(dict(tile=tile, lane=number, path=path.as_posix(), lane_sha=expected,
                                  published_sha=actual, before_sha=previous, match=expected == actual))
        for path in sorted(p.relative_to(CENTRAL) for p in (CENTRAL / tile_path).rglob("*") if p.is_file()):
            if path not in local_files:
                actual, previous = sha(CENTRAL / path), sha(BACKUP.joinpath(*path.parts[3:]))
                retained.append(dict(tile=tile, path=path.as_posix(), published_sha=actual,
                                     before_sha=previous, retained_from_backup=actual == previous))
        print(tile, "manifest", len(expected_paths), "aux", len(local_files - expected_paths), flush=True)
    save("published-sha256.csv", rows)
    save("published-auxiliary.csv", auxiliary)
    if retained:
        save("published-retained.csv", retained)
    print("Products", sum(r["match"] for r in rows), len(rows),
          "changed/new", sum(r["published_sha"] != r["before_sha"] for r in rows),
          "aux", sum(r["match"] for r in auxiliary), len(auxiliary), "retained", len(retained))
    return any(not r["match"] for r in rows + auxiliary) or bool(retained)



if __name__ == "__main__":
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    raise SystemExit({"branch": branch, "products": products}[sys.argv[1]](ownership()))
