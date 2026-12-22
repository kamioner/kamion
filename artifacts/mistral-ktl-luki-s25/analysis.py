"""Analiza luk KTL (tylko odczyt): przyczyna braku .ktl dla 100 kafli planu etapu 3
+ podlaskie-066-100 / 068-116 + 2 pliki spoza manifestu (115-072/073).

Uruchomienie (cwd = worktree):
  cmd //c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/mistral-ktl-luki-s25/analysis.py
"""
import csv
import json
import re
import sys
from pathlib import Path

ROOT = Path.cwd()                      # worktree zadania
MAIN = Path(r"C:/Users/matma/Documents/Claude/kamion")
ARCH = Path(r"F:/kamion-archiwum/ktl-podlasie")
DANE = MAIN / "artifacts" / "codex-etap3-dane-s25"
PLAN = MAIN / "artifacts" / "codex-etap3-plan-s25"
AUDIT = MAIN / "artifacts" / "mistral-audyt-plikow-ktl-s25"

sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from shapely.geometry import box                     # noqa: E402
from ktl import grid                                 # noqa: E402
from terrain import nmt_sheet                        # noqa: E402
from powiaty import load as load_powiaty            # noqa: E402
from powiaty import powiaty_for_bbox                # noqa: E402
import fetch_osm                                     # noqa: E402

RAW_GUGIK = ROOT / "Data" / "raw" / "gugik"
WOJ_ADMIN = ROOT / "Data" / "Admin" / "powiaty_prg_podlasie.geojson"
EXTRA_NMT_ROOTS = (
    ROOT / "Data" / "raw" / "nmt-grajewo-2025",
    ROOT / "Data" / "raw" / "nmt-monki-2025",
    ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "nmt",
    Path(r"F:/kamion-archiwum/cache-prep/podlaskie-057-111/Data/raw/gugik/podlasie-s25"),
)


def index_asc(found, folder, recursive_one=False):
    if not folder.is_dir():
        return
    patterns = ["*.asc"] + (["*/*.asc"] if recursive_one else [])
    for pattern in patterns:
        for path in folder.glob(pattern):
            parts = path.stem.split("_", 2)
            godlo = parts[2] if len(parts) == 3 else path.stem
            found.setdefault(godlo, path)


print("budowanie indeksu NMT...", flush=True)
_NMT = {}
index_asc(_NMT, RAW_GUGIK, recursive_one=True)
for root in EXTRA_NMT_ROOTS:
    index_asc(_NMT, root, recursive_one=True)
print("arkuszy NMT w indeksie:", len(_NMT), flush=True)

_, POWIATY = load_powiaty(WOJ_ADMIN)


def needed_sheets(bbox):
    x0, y0, x1, y1 = bbox
    need = set()
    for x in (x0 + 1.0, (x0 + x1) / 2, x1 - 1.0):
        for y in (y0 + 1.0, (y0 + y1) / 2, y1 - 1.0):
            need.add(nmt_sheet(x, y))
    return need


def bdot_path(teryt, layer="OT_BUBD_A"):
    folder = RAW_GUGIK / f"bdot10k-{teryt}" / "gpkg"
    path = folder / f"PL.PZGiK.335.BDOT10k.{teryt}__{layer}.gpkg"
    if path.is_file():
        return path
    extra = ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "bdot" / f"bdot10k-{teryt}" / "gpkg" / path.name
    return extra if extra.is_file() else None


print("sprawdzanie OSM PBF...", flush=True)
PBF = fetch_osm.cached_pbf()
print("pbf:", PBF, flush=True)

# --- dane pomocnicze -------------------------------------------------------
gaps_rows = list(csv.reader((AUDIT / "ktl-gaps.csv").read_text(encoding="utf-8-sig").splitlines()))
gaps = [r[1] for r in gaps_rows[1:] if r and r[0] == "plan_missing_on_disk"]
not_in_manifest = [r[1] for r in gaps_rows[1:] if r and r[0] == "on_disk_not_in_manifest"]
EXTRA_TILES = ["podlaskie-066-100", "podlaskie-068-116"]
TILES = gaps + EXTRA_TILES + not_in_manifest
print("luk planu:", len(gaps), "| poza manifestem:", not_in_manifest, "| extra:", EXTRA_TILES, flush=True)

plan = set((PLAN / "etap3-tiles.txt").read_text(encoding="utf-8-sig").split())
blocked0 = set((PLAN / "blocked-tiles.txt").read_text(encoding="utf-8-sig").split())
extended = {r["tile"]: r for r in csv.DictReader((DANE / "extended.csv").open(encoding="utf-8-sig"))}
remaining = {r["tile"]: r for r in csv.DictReader((DANE / "remaining.csv").open(encoding="utf-8-sig"))}
extra_json = json.loads((DANE / "extra.json").read_text(encoding="utf-8"))
logs_json = json.loads((DANE / "logs.json").read_text(encoding="utf-8"))
before = json.loads((DANE / "before.json").read_text(encoding="utf-8"))
after = json.loads((DANE / "after.json").read_text(encoding="utf-8"))
coverage = {r["id"]: r for r in csv.DictReader((ROOT / "Data" / "Plans" / "podlasie-s25" / "coverage.csv").open(encoding="utf-8-sig"))}
manifest = json.loads((ARCH / "manifest.json").read_text(encoding="utf-8"))["tiles"]

# dispatch: wszystkie karty eksportowe z tiles.txt + linie BLOCKED z logow
want = set(TILES)
dispatched = {}
blocked_log = {}
card_dirs = sorted(p for p in (MAIN / "artifacts").glob("codex-ktl-*-s25") if p.is_dir())
print("kart eksportowych:", len(card_dirs), flush=True)
for d in card_dirs:
    tp = d / "tiles.txt"
    if tp.is_file():
        for t in tp.read_text(encoding="utf-8-sig").split():
            if t in want:
                dispatched.setdefault(t, []).append(d.name)
    for p in sorted([*d.glob("*.log"), *d.glob("*.txt")]):
        if p.name in ("tiles.txt", "prompt.full.md"):
            continue
        try:
            head = p.open("rb").read(2)
            enc = "utf-16" if head in (b"\xff\xfe", b"\xfe\xff") else "utf-8-sig"
            for line in p.open(errors="replace", encoding=enc):
                m = re.match(r"^BLOCKED (podlaskie-\d+-\d+) (\[.*?\])", line)
                if m and m[1] in want:
                    try:
                        blocked_log.setdefault(m[1], []).append((d.name, p.name, json.loads(m[2].replace("'", '"')) if False else m[2]))
                    except Exception:
                        blocked_log.setdefault(m[1], []).append((d.name, p.name, m[2]))
                    continue
                m = re.match(r"^BLOCKED (podlaskie-\d+-\d+) (.+)$", line.strip())
                if m and m[1] in want:
                    blocked_log.setdefault(m[1], []).append((d.name, p.name, m[2]))
        except Exception:
            pass

print("sprawdzono dispatch/BLOCKED", flush=True)

WOJ = grid.voivodeship()


def availability_now(tile):
    bbox = grid.bbox_of(tile)
    need = needed_sheets(bbox)
    need = need | set(extra_json.get(tile, []))
    missing_nmt = sorted(need - _NMT.keys())
    try:
        counties = powiaty_for_bbox(bbox, boundaries=POWIATY)
    except ValueError:
        counties = ()
    missing_bdot = [c for c in counties if bdot_path(c) is None]
    reasons = []
    if missing_nmt:
        reasons.append("nmt:" + ",".join(missing_nmt))
    if not counties:
        reasons.append("prg")
    if missing_bdot:
        reasons.append("bdot:" + ",".join(missing_bdot))
    if PBF is None:
        reasons.append("osm")
    return {
        "ready": not reasons,
        "reasons": reasons,
        "powiaty": list(counties),
        "needed": sorted(need),
        "missing_nmt": missing_nmt,
    }


rows = []
for t in TILES:
    bbox = grid.bbox_of(t)
    av = availability_now(t)
    b = box(*bbox)
    inter = WOJ.intersection(b).area
    ext = extended.get(t, {})
    rem = remaining.get(t, {})
    cov = coverage.get(t, {})
    on_disk = (ARCH / f"{t}.ktl").is_file()
    rows.append({
        "tile": t,
        "kind": ("gap" if t in gaps else "extra_region" if t in EXTRA_TILES else "on_disk_not_in_manifest"),
        "in_plan_etap3": t in plan,
        "in_blocked_tiles_txt": t in blocked0,
        "in_regions_dir": (ROOT / "Data" / "Regions" / t).is_dir(),
        "on_disk_F": on_disk,
        "in_manifest_F": t in manifest,
        "dispatched_cards": ";".join(dispatched.get(t, [])),
        "blocked_log": " || ".join(f"{c}/{f}:{r}" for c, f, r in blocked_log.get(t, [])),
        "ext_nodata_nodes": ext.get("nodata_nodes", ""),
        "ext_missing": ext.get("missing", ""),
        "in_remaining": t in remaining,
        "rem_nodata": rem.get("nodata_nodes", ""),
        "rem_missing": rem.get("missing", ""),
        "logs_json": json.dumps(logs_json.get(t, []), ensure_ascii=False),
        "before_json": json.dumps(before.get(t, []), ensure_ascii=False),
        "after_json": json.dumps(after.get(t, []), ensure_ascii=False),
        "cov_card": cov.get("card", ""),
        "cov_counties": cov.get("counties", ""),
        "cov_nmt": cov.get("nmt", ""),
        "cov_orto": cov.get("orto", ""),
        "cov_missing_nmt": cov.get("missing_nmt", ""),
        "cov_missing_orto": cov.get("missing_orto", ""),
        "avail_ready": av["ready"],
        "avail_reasons": "|".join(av["reasons"]),
        "powiaty_now": ",".join(av["powiaty"]),
        "needed_sheets": ",".join(av["needed"]),
        "missing_nmt_now": ",".join(av["missing_nmt"]),
        "woj_intersect_m2": round(inter, 1),
        "woj_share": round(inter / b.area, 6),
    })

out_json = ROOT / "artifacts" / "mistral-ktl-luki-s25" / "analysis.json"
out_json.write_text(json.dumps(rows, indent=1, ensure_ascii=False), encoding="utf-8")

cols = list(rows[0].keys())
with (ROOT / "artifacts" / "mistral-ktl-luki-s25" / "analysis.csv").open("w", newline="", encoding="utf-8") as f:
    w = csv.DictWriter(f, fieldnames=cols)
    w.writeheader()
    w.writerows(rows)

print("wierszy:", len(rows))
for r in rows:
    print(r["tile"], r["kind"], "plan" if r["in_plan_etap3"] else "NIE-plan", "disk" if r["on_disk_F"] else "BRAK-dysk",
          "manifest" if r["in_manifest_F"] else "BRAK-manifest", "| avail:", r["avail_reasons"] or "READY",
          "| nodata:", r["ext_nodata_nodes"], "| missing:", r["missing_nmt_now"] or r["ext_missing"],
          "| woj_share:", r["woj_share"], "| cards:", len(r["dispatched_cards"].split(";")) if r["dispatched_cards"] else 0)
print("OK ->", out_json.name)
