"""Prepare KTL lab inputs for Polish sign faces. Read-only GIS; writes only artifacts."""
from __future__ import annotations

import collections
import json
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
sys.path.insert(0, str(ROOT / "tools" / "worldgen" / "ktl"))

from streetscape import signs as SG  # noqa: E402
from streetscape.signs_route import parse_traffic_sign  # noqa: E402
from lab_profile import upgrade  # noqa: E402

OWNER = "codex-ktl-q4-02-s25"
OUT = ROOT / "artifacts" / OWNER
FACES = OUT / "faces"
WORLD = ROOT / "Data" / "raw" / "derived" / "knyszyn-w" / "world"
REG = ROOT / "Data" / "Regions" / "knyszyn-w"
BASE_SRC = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-jakosc3-s25\base.ktl")
JAKOSC3 = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-jakosc3-s25")


def load_instances():
    rows = []
    for path in sorted(WORLD.glob("instances_*.json")):
        rows.extend(json.loads(path.read_bytes())["instances"])
    return rows


def osm_codes():
    src = json.loads((REG / "generated" / "streetscape_sources.json").read_bytes())
    raw = collections.Counter()
    parsed = collections.Counter()
    skipped = collections.Counter()
    for node in src["osm"]["nodes"]:
        tags = node.get("tags") or {}
        ts = tags.get("traffic_sign")
        hw = tags.get("highway")
        if not ts and hw not in ("give_way", "stop"):
            continue
        raw[str(ts or hw)] += 1
        if ts:
            codes = parse_traffic_sign(ts, tags)
        else:
            codes = ["A-7" if hw == "give_way" else "B-20"]
        for code in codes:
            parsed[code] += 1
            if not SG.is_known(code):
                skipped[code] += 1
    return raw, parsed, skipped


def write_faces(codes):
    FACES.mkdir(parents=True, exist_ok=True)
    written = []
    missing = []
    for code in sorted(codes):
        if not SG.is_known(code):
            missing.append(code)
            continue
        _, image = SG.face(code)
        dest = FACES / f"{code}.png"
        image.save(dest)
        written.append({"code": code, "size": list(image.size), "mode": image.mode, "bytes": dest.stat().st_size})
    return written, missing


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rows = load_instances()
    plates = collections.Counter(r["p"][6:] for r in rows if r["p"].startswith("plate_"))
    posts = [r for r in rows if r["p"] == "sign_post"]
    raw, parsed, skipped = osm_codes()
    written, missing = write_faces(plates)
    if missing:
        raise SystemExit(f"plates without a face generator: {missing}")

    lines = []
    for row in posts:
        qe = round((row["e"] + 1024) * 25)
        qn = round((row["n"] + 1024) * 25)
        lines.append(f"{qe} {qn} {row['sz']:.3f}")
    (OUT / "signs-sz.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")

    base = OUT / "base.ktl"
    if not base.exists():
        shutil.copy2(BASE_SRC, base)
    graph = json.loads((REG / "roads.graph.json").read_bytes())
    sources = json.loads((REG / "generated" / "streetscape_sources.json").read_bytes())
    detail, rural, changed = upgrade(base.read_bytes(), graph, sources, True)
    (OUT / "detail.ktl").write_bytes(detail)

    models = collections.Counter()
    for row in rows:
        if max(abs(row["e"]), abs(row["n"])) <= 1024:
            name = row["p"]
            if name.startswith("tree_"):
                name += "_" + str(row.get("v", 0))
            models[name] += 1
    props = sorted(k for k in models if not k.startswith("tree_") or k.startswith("tree_floor"))
    (OUT / "props.txt").write_text("\n".join(props) + "\n", encoding="utf-8")

    before_dir = OUT / "before-src.txt"
    copied = []
    for weather in ("clear", "overcast"):
        for cam in ("polna", "fields", "above"):
            src = JAKOSC3 / f"after-{weather}-{cam}.png"
            dst = OUT / f"before-{weather}-{cam}.png"
            if src.exists():
                shutil.copy2(src, dst)
                copied.append(dst.name)
    before_dir.write_text("\n".join(copied) + "\n", encoding="utf-8")

    report = {
        "plates": dict(plates),
        "posts": len(posts),
        "sz_min": min(r["sz"] for r in posts),
        "sz_max": max(r["sz"] for r in posts),
        "osm_raw": dict(raw),
        "osm_parsed": dict(parsed),
        "skipped": dict(skipped),
        "faces": written,
        "detail_bytes": int(len(detail)),
        "rural": int(rural),
        "lowered": int(changed),
        "before_copied": copied,
        "props": props,
    }
    (OUT / "prepare.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    print(json.dumps({k: report[k] for k in ("plates", "posts", "skipped", "detail_bytes", "before_copied")},
                     ensure_ascii=False))
    if len(detail) > 2_000_000:
        raise SystemExit(f"tile over budget: {len(detail)}")


if __name__ == "__main__":
    main()
