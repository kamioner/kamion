"""Refresh the start-menu region catalog (ADR 0229) from the region data in git.

    python scripts/export-region-catalog.py            # rewrite routeLengthM / startS from Data/Regions/*/route_start.json
    python scripts/export-region-catalog.py --check    # exit 1 when the catalog is stale or inconsistent (CI / review)
    python scripts/export-region-catalog.py --register-stage 1   # register a complete, imported stage

Catalog: game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json (Resources, loaded by
Game.Gameplay.RegionCatalog in the Boot menu and read by Game.Editor.Build.RegionBuildList for `-Regions`).
Authored fields (kept as they are): id, label, group, order of the list, aliases, sets (except the derived ones below).
Derived fields (rewritten here): routeLengthM (route_start.json length_m), startS (ADR 0262: 12 m from the route start
when the route starts inside the region - the depot gate of region C; EDGE_START_S_M when the route starts ON the
region edge, i.e. its first graph node is a `boundary` node of roads.graph.json - the importer closes such a road with a
barrier row up to 60 m inside the tile (WorldEdgeBuilder.ClosureSetbackM, ADR 0169) and the start has to stand behind
it; clamped so that at least MIN_AHEAD_M of route remains). If the clamp would move an edge start below
EDGE_START_S_M, the route must be explicitly marked no_standalone_start. Both export and --check warn when
this limit reduces a valid authored start_s_m. The importer bakes the same startS as the scene spawn
(WorldSceneBuilder). The exact closure geometry is NOT copied here (ADR 0169 p.2): the EditMode test
StartClearanceTests checks every startS of this catalog against the real closures. Also derived: the DERIVED_SETS
(ADR 0267: d67-full = d67 + the D71 extras; the C# resolver does not nest sets, so the list is expanded here).
Duplicate set names are rejected before refresh. Writes are refused when the refreshed catalog still has
inconsistent references or region entries.
Standard library only (no uv needed).
"""
from __future__ import annotations

import argparse
import csv
import json
import math
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
CATALOG = REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
REGIONS = REPO / "Data/Regions"
PLANS = REPO / "Data/Plans"
MENU_TEXT = PLANS / "region_menu.authored.csv"
SCENES = REPO / "game/Assets/_Generated/World"
SPAWN_S_M = 12.0       # StartClearance.DefaultStartS: route that starts inside the region
CLOSURE_SETBACK_M = 60.0   # WorldEdgeBuilder.ClosureSetbackM (ADR 0169): the closure stands at most this far from the edge
BEHIND_CLOSURE_M = 25.0    # StartClearance.BehindClosureM: tractor origin behind the row (trailer rear end 13.7 m clear) - WORKING_VALUE
SKEW_ALLOWANCE_M = 5.0     # the lane centre meets a skewed row later than the road axis (measured: up to 1.2 m, bialystok-maczka) - WORKING_VALUE
EDGE_START_S_M = CLOSURE_SETBACK_M + BEHIND_CLOSURE_M + SKEW_ALLOWANCE_M
AHEAD_FREE_M = 300.0   # StartClearance.AheadFreeM: open route ahead of the start (ADR 0262 task) - WORKING_VALUE
MIN_AHEAD_M = 100.0    # keep >= 100 m before the tile-end closure (closure 60 m before the edge, ADR 0169) - WORKING_VALUE

# Ring tiles of ADR 0231 in driving order (owner decision 2026-11-16: the ring is part of d67-full).
RING_0231 = [
    "dk65-monki-02", "dk65-monki-03", "dk65-monki-04", "dk65-monki-05", "dk65-monki-06", "dk65-monki-07", "monki-e", "monki",
    "dw671-tykocin-02", "dw671-tykocin-03", "dw671-tykocin-04", "dw671-tykocin-05", "dw671-tykocin-06",
    "dw671-tykocin-07", "dw671-tykocin-08", "dw671-tykocin-09", "tykocin",
    "dw671-jasionowka-01",
]

# S8 / DK8 Jeroniki / Porosly tiles and the 3 DK19 city tiles (lead decision 2026-11-19, build #2 report): the full build
# set carries every catalog region, so `-Regions d67-full` needs no hand-written list (was artifacts/full-build-2-s24/regions.spec).
S8_DK19 = [
    "s8-01", "s8-02", "s8-03", "s8-04", "s8-05", "dk8-s8-jeroniki", "bialystok-porosly",
    "bialystok-wygoda", "bialystok-bojary", "bialystok-mickiewicza",
    "bialystok-krywlany",          # ADR 0314 (krywlany-s24): Krywlany airfield tile, Dojlidy corner link
    "dk8-wasilkow-01", "dk8-wasilkow-02", "dk8-wasilkow-03", "dk8-korycin-01",   # ADR 0315 (s8-north): DK8 north
]

# Derived sets (ADR 0267, owner decision D71): name -> (base set, extra region ids, note). Written after the base set.
DERIVED_SETS: dict[str, tuple[str, list[str], str]] = {
    "d67-full": (
        "d67",
        ["bialystok-dojlidy", "knyszyn-w", "dk65-monki-01", "dw671-tykocin-01", *RING_0231, *S8_DK19],
        "D71: d67 + Dojlidy, Knyszyn-W, Monki, Tykocin; owner decision 2026-11-16: + the 18 ring tiles of ADR 0231 "
        "(DK65 to Monki, DW671 to Tykocin, DW671 towards Jasionowka); 2026-11-19: + S8 01-05, DK8 Jeroniki, Porosly, "
        "DK19 Wygoda / Bojary / Mickiewicza, Krywlany (ADR 0314), DK8 Wasilkow 01-03 / Korycin 01 (ADR 0315) - every catalog region. Build size not measured with the ring (ADR 0267).",
    ),
}


def apply_derived_sets(cat: dict, changes: list[str]) -> list[str]:
    """Refresh derived sets in place and return errors for missing base sets."""
    sets = cat.setdefault("sets", [])
    errors: list[str] = []
    for name, (base_name, extra, note) in DERIVED_SETS.items():
        base = next((s for s in sets if s.get("name") == base_name), None)
        if base is None:
            errors.append(f"set {name}: base set {base_name} missing")
            continue
        regions: list[str] = []
        for r in list(base["regions"]) + extra:
            if r not in regions:
                regions.append(r)
        want = {"name": name, "note": note, "regions": regions}
        name_key = ordinal_ignore_case_key(name)
        cur = next((i for i, s in enumerate(sets) if ordinal_ignore_case_key(s.get("name") or "") == name_key), None)
        if cur is None:
            changes.append(f"set {name}: missing (derived from {base_name})")
            sets.insert(sets.index(base) + 1, want)
        elif sets[cur] != want:
            changes.append(f"set {name}: stale (derived from {base_name} + {', '.join(extra)})")
            sets[cur] = want
    return errors


NO_START_BELOW_M = EDGE_START_S_M + AHEAD_FREE_M + CLOSURE_SETBACK_M   # ADR 0231 §5a: 450 m
DUPLICATE_FIELD = object()


def mark_duplicate_field(pairs: list[tuple[str, object]], field: str) -> dict[str, object]:
    """Keep duplicates visible until the object containing the relevant field is selected."""
    fields = {}
    for key, value in pairs:
        fields[key] = DUPLICATE_FIELD if key == field and key in fields else value
    return fields


def starts_on_region_edge(region_id: str, route: dict) -> bool:
    """True when the first graph node of the start route is a boundary node (the road is cut by the region edge)."""
    nodes = route.get("graph_nodes") or []
    graph = REGIONS / region_id / "roads.graph.json"
    if not nodes or not graph.exists():
        raise SystemExit(f"{region_id}: route_start.json graph_nodes or roads.graph.json missing")
    first = nodes[0]
    data = json.loads(
        graph.read_text(encoding="utf-8"),
        object_pairs_hook=lambda pairs: mark_duplicate_field(pairs, "boundary"),
    )
    matches = [index for index, node in enumerate(data["nodes"]) if node["id"] == first]
    if not matches:
        raise SystemExit(f"{region_id}: route node {first} is not in roads.graph.json (route_start.json stale: scripts/export-route.py)")
    if len(matches) > 1:
        records = ", ".join(f"nodes[{index}]" for index in matches)
        raise SystemExit(f"{graph}: {region_id}: route node {first}: duplicate records at {records}")
    boundary = data["nodes"][matches[0]].get("boundary", False)
    if boundary is DUPLICATE_FIELD:
        raise SystemExit(f"{graph}: {region_id}: route node {first}: duplicate key 'boundary'")
    if not isinstance(boundary, bool):
        raise SystemExit(f"{graph}: {region_id}: route node {first}: 'boundary' must be a JSON boolean (true or false)")
    return boundary


def derived(region_id: str) -> dict:
    route = REGIONS / region_id / "route_start.json"
    if not route.exists():
        raise SystemExit(f"{region_id}: {route.relative_to(REPO)} missing (scripts/export-route.py)")
    data = json.loads(route.read_text(encoding="utf-8"))
    raw_length = data.get("length_m")
    invalid_length = (
        f"{region_id}: route_start.json length_m must be finite and positive "
        f"at catalog precision (0.01 m); got {raw_length!r}"
    )
    if isinstance(raw_length, bool):
        raise SystemExit(invalid_length)
    try:
        length = float(raw_length)
    except (TypeError, ValueError, OverflowError):
        raise SystemExit(invalid_length) from None
    catalog_length = round(length, 2)
    if not math.isfinite(length) or catalog_length <= 0:
        raise SystemExit(invalid_length)
    on_edge = starts_on_region_edge(region_id, data)
    wanted = EDGE_START_S_M if on_edge else SPAWN_S_M
    # ADR 0231 §5a: a corner tile whose corridor stretch is too short for any start behind the entry closure carries the
    # authored marker no_standalone_start (route_endpoints.json); the catalog gets noStart = true and the start menu does
    # not offer the tile. A true marker requires an edge route shorter than the rule start + the open route the start
    # needs ahead (AHEAD_FREE_M, StartClearance.AheadFreeM) + the exit closure (CLOSURE_SETBACK_M).
    endpoints_path = REGIONS / region_id / "route_endpoints.json"
    endpoints = {}
    if endpoints_path.exists():
        endpoints = json.loads(
            endpoints_path.read_text(encoding="utf-8"),
            object_pairs_hook=lambda pairs: mark_duplicate_field(pairs, "start_s_m"),
        )
    authored = endpoints.get("start_s_m")
    if authored is DUPLICATE_FIELD:
        raise SystemExit(f"{endpoints_path}: {region_id}: duplicate key 'start_s_m'")
    no_standalone_start = endpoints.get("no_standalone_start", False)
    if not isinstance(no_standalone_start, bool):
        raise SystemExit(f"{endpoints_path}: {region_id}: no_standalone_start must be a JSON boolean (true or false)")
    latest_start = length - MIN_AHEAD_M
    if no_standalone_start:
        if not on_edge or length >= NO_START_BELOW_M:
            raise SystemExit(f"{region_id}: no_standalone_start on a route of {length} m that has a valid start "
                             f"(edge route: {on_edge}, needs < {NO_START_BELOW_M} m) - remove the marker")
        return {"routeLengthM": catalog_length, "startS": round(max(0.0, min(wanted, latest_start)), 2),
                "noStart": True}
    if on_edge and latest_start < EDGE_START_S_M:
        raise SystemExit(f"{region_id}: route_endpoints.json requires no_standalone_start: true for an edge route of "
                         f"{length} m: start must be at least {EDGE_START_S_M} m with {MIN_AHEAD_M} m of route remaining")
    # authored start (owner decision, survives regeneration): Data/Regions/<id>/route_endpoints.json "start_s_m" moves
    # the start further along the route (e.g. dk65-06: past the roundabout the rule start fell on); never closer to
    # the route start than the rule, so the start stays behind the region-edge closure
    if authored is not None:
        requested = float(authored)
        if not math.isfinite(requested):
            raise SystemExit(f"{region_id}: route_endpoints.json start_s_m must be finite; got {authored!r}")
        if requested < wanted:
            raise SystemExit(f"{region_id}: route_endpoints.json start_s_m {authored} < rule start {wanted} m")
        wanted = requested
    start = max(0.0, min(wanted, latest_start))
    effective = round(start, 2)
    if authored is not None and start < wanted:
        print(f"warning: {region_id}: route_endpoints.json start_s_m requested {wanted} m -> "
              f"effective {effective} m (keep {MIN_AHEAD_M} m before the end of the {length} m route)",
              file=sys.stderr)
    return {"routeLengthM": catalog_length, "startS": effective}


def register_stage(cat: dict, stage: int) -> None:
    """Apply the authored menu text in queue order after the whole stage is imported."""
    plan_dir = PLANS / f"d67-etap{stage}"
    menu = plan_dir / MENU_TEXT.name
    with (menu if menu.is_file() else MENU_TEXT).open(encoding="utf-8", newline="") as stream:
        rows = [row for row in csv.DictReader(stream) if int(row["stage"]) == stage]
    with (plan_dir / "queue.csv").open(encoding="utf-8", newline="") as stream:
        queue = list(csv.DictReader(stream))
    ids = [row["id"] for row in rows]
    if not ids or len(ids) != len(set(ids)) or ids != [row["tile"] for row in queue]:
        raise SystemExit(f"Etap {stage}: region_menu.authored.csv nie odpowiada kolejce")

    fields = {}
    for row, plan in zip(rows, queue):
        rid = row["id"]
        if not row["label"].strip() or not row["description"].strip():
            raise SystemExit(f"{rid}: brak nazwy lub opisu menu")
        # RegionScenes.ScenePathFor / TileScenePathFor: the build needs the Low scene and streaming needs its tile.
        for suffix in ("", "_Tile"):
            scene = SCENES / rid / f"World_{rid}{suffix}.unity"
            if not scene.is_file() or scene.stat().st_size == 0:
                raise SystemExit(f"{rid}: brak lub pusta zaimportowana scena {scene.name}")
        group = {"S8W": "S8 i DW671", "DK65 N": "DK65"}.get(plan["chain"], plan["chain"])
        fields[rid] = dict(label=row["label"], group=group, description=row["description"], stage=stage)

    known = {r["id"]: r for r in cat["regions"]}
    for rid, metadata in fields.items():
        if rid not in known:
            known[rid] = {"id": rid}
            cat["regions"].append(known[rid])
        known[rid].update(metadata)


def city_menu(pending):
    """Validate all pending tiles before registration can change either region list."""
    wanted = set(pending)
    lines = {}
    menu = {}
    with MENU_TEXT.open(encoding="utf-8", newline="") as stream:
        reader = csv.DictReader(stream, strict=True)
        try:
            seen = set()
            for column in reader.fieldnames or ():
                if column in seen:
                    raise SystemExit(f"{MENU_TEXT.name}: duplicate column {column!r}")
                seen.add(column)
            missing = [name for name in ("id", "stage", "label", "description") if name not in seen]
            if missing:
                raise SystemExit(f"{MENU_TEXT.name}: missing columns: {', '.join(missing)}")
            for row in reader:
                rid = row["id"]
                if rid not in wanted:
                    continue
                if None in row:  # DictReader stores fields beyond the header under None.
                    raise SystemExit(f"{MENU_TEXT.name}: line {reader.line_num}: {rid}: extra CSV fields")
                if rid in lines:
                    raise SystemExit(f"{rid}: duplicate in {MENU_TEXT.name}, lines {lines[rid]} and {reader.line_num}")
                lines[rid] = reader.line_num
                menu[rid] = row
        except csv.Error as exc:
            # DictReader.line_num still points to the last successfully read record.
            raise SystemExit(f"{MENU_TEXT.name}: line {reader.line_num + 1}: invalid CSV: {exc}") from None

    with (PLANS / "d67-etap4/queue.csv").open(encoding="utf-8", newline="") as stream:
        dw676 = {row["tile"] for row in csv.DictReader(stream) if row["chain"] == "DW676"}
    entries = {}
    for rid in pending:
        if rid not in menu:
            raise SystemExit(f"{rid}: missing row in {MENU_TEXT.name}")
        row = menu[rid]
        stage, group = (4, "DW676") if rid in dw676 else (0, "Białystok")
        if row["stage"] != str(stage):
            raise SystemExit(f"{rid}: invalid stage {row['stage']!r}, expected {stage}")
        entries[rid] = dict(id=rid, label=row["label"], description=row["description"],
                            group=group, stage=stage)
    return entries


def sync_city(cat, variant, requested):
    """Keep pending tiles outside both Unity regions arrays, even after a partial route export."""
    pending = variant["candidates"]
    first_index = {}
    for index, rid in enumerate(pending):
        if rid in first_index:
            raise SystemExit(
                f"{rid}: duplicate in variant.candidates[{first_index[rid]}] and variant.candidates[{index}]"
            )
        first_index[rid] = index
    if set(requested) - first_index.keys():
        raise SystemExit("Only pending Białystok tiles can be registered")
    menu = city_menu(pending)
    known = {r["id"] for r in cat["regions"]}
    candidates = []
    for rid in pending:
        entry = menu[rid]
        if rid not in requested and rid not in known:
            candidates.append(entry)
            continue
        manifest = REGIONS / rid / "generated/world_manifest.json"
        if not manifest.is_file() or not manifest.stat().st_size:
            raise SystemExit(f"{rid}: missing or empty {manifest.name}")
        try:
            data = json.loads(manifest.read_text(encoding="utf-8"))
        except (ValueError, OSError) as exc:
            raise SystemExit(f"{rid}: {manifest.name}: invalid JSON or unreadable file: {exc}") from None
        if not isinstance(data, dict):
            raise SystemExit(f"{rid}: {manifest.name}: expected a JSON object")
        if data.get("region") != rid:
            raise SystemExit(f"{rid}: {manifest.name}: expected region {rid!r}, got {data.get('region')!r}")
        for suffix in ("", "_Tile"):
            path = SCENES / rid / f"World_{rid}{suffix}.unity"
            if not path.is_file() or not path.stat().st_size:
                raise SystemExit(f"{rid}: missing or empty {path.name}")
        if rid not in known:
            cat["regions"].append(entry)
        variant["regions"].append(rid)
    variant["candidates"] = [r["id"] for r in candidates]
    cat["candidates"] = candidates


def ordinal_ignore_case_key(value: str) -> str:
    """Match the ordinal, case-insensitive comparison in RegionCatalog."""
    letters = []
    for letter in value:
        upper = letter.upper()
        if len(upper) != 1:
            # Greek letters with a prosgegrammeni have a simple uppercase form
            # exposed by title(), while upper() expands them into two letters.
            upper = letter.title()
        # Ordinal comparison neither expands letters nor folds non-ASCII letters into ASCII.
        letters.append(upper if len(upper) == 1 and upper.isascii() == letter.isascii() else letter)
    return "".join(letters)


def pending_ids(cat: dict, known_ids: set[str] | None = None) -> set[str]:
    """Ids that may carry a route_start.json before menu registration (the pending set of main()):
    catalog candidates, whole stage queues that are not registered at all, and podlaskie-s25 coverage
    cards not registered yet (a GIS card exports its control route before scene import)."""
    if known_ids is None:
        known_ids = {r["id"] for r in cat["regions"]}
    pending = {entry["id"] for entry in cat.get("candidates", [])}
    # register_stage publishes the entire queue. Never exempt a partially registered stage.
    for path in sorted(PLANS.glob("d67-etap*/queue.csv")):
        if not path.parent.name.removeprefix("d67-etap").isdigit():
            continue
        with path.open(encoding="utf-8-sig", newline="") as stream:
            tiles = {row["tile"] for row in csv.DictReader(stream)}
        if tiles.isdisjoint(known_ids):
            pending.update(tiles)
    # Podlasie GIS cards carry control routes before scene import and menu registration.
    coverage = PLANS / "podlasie-s25/coverage.csv"
    if coverage.is_file():
        with coverage.open(encoding="utf-8-sig", newline="") as stream:
            pending.update(row["id"] for row in csv.DictReader(stream)
                           if row["id"].startswith("podlaskie-") and row["id"] not in known_ids)
    return pending


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser()
    mode = ap.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true")
    mode.add_argument("--register-city", nargs="+", metavar="TILE",
                      help="Register accepted Białystok tiles after scene import")
    stages = [int(suffix) for path in sorted(PLANS.glob("d67-etap*/queue.csv"))
              if (suffix := path.parent.name.removeprefix("d67-etap")).isdigit()]
    mode.add_argument("--register-stage", type=int, choices=stages)
    a = ap.parse_args(argv)
    cat = json.loads(CATALOG.read_text(encoding="utf-8"))
    set_names: dict[str, tuple[int, str]] = {}
    for index, entry in enumerate(cat.get("sets", [])):
        name = entry.get("name")
        if name is None:
            continue
        first_index, first_name = set_names.setdefault(ordinal_ignore_case_key(name), (index, name))
        if index != first_index:
            print(f"duplicate set name: sets[{first_index}].name {first_name!r} conflicts with "
                  f"sets[{index}].name {name!r}", file=sys.stderr)
            return 1
    aliases: dict[str, tuple[str, str]] = {}
    for entry in cat.get("aliases", []):
        alias, region = entry["alias"], entry["region"]
        first_alias, first_region = aliases.setdefault(ordinal_ignore_case_key(alias), (alias, region))
        if region != first_region:
            print(f"conflicting alias {first_alias!r} -> {first_region!r}, {alias!r} -> {region!r}", file=sys.stderr)
            return 1
    if a.register_stage is not None:
        register_stage(cat, a.register_stage)
    changes: list[str] = []
    city = REPO / "Data/build_regions.bialystok-full.json"
    city_data = None
    if city.is_file() and CATALOG.is_relative_to(REPO / "game"):
        variant = json.loads(city.read_text(encoding="utf-8"))
        before = variant["regions"].copy()
        previous = cat.get("candidates")
        sync_city(cat, variant, a.register_city or [])
        if previous != cat["candidates"]:
            changes.append("Białystok: refresh catalog candidates")
        if before != variant["regions"]:
            changes.append("Białystok: refresh build variant")
            city_data = json.dumps(variant, ensure_ascii=False, indent=2) + "\n"
    elif a.register_city:
        raise SystemExit("missing Białystok build variant")
    errors = apply_derived_sets(cat, changes)
    ids = [r["id"] for r in cat["regions"]]
    known_ids = set(ids)
    # Standalone copies of the catalog also distinguish pending routes from unknown IDs.
    pending = pending_ids(cat, known_ids)
    ids_by_alias_key = {ordinal_ignore_case_key(rid): rid for rid in ids}
    on_disk = sorted(p.name for p in REGIONS.iterdir() if (p / "route_start.json").exists())
    for rid in on_disk:
        if rid not in known_ids and rid not in pending:
            errors.append(f"region {rid} has route_start.json but no catalog entry (add id + label by hand)")
    if len(known_ids) != len(ids):
        errors.append("duplicate region ids in the catalog")
    for s in cat.get("sets", []):
        for t in s["regions"]:
            if t not in known_ids:
                errors.append(f"set {s['name']}: unknown region {t}")
    for al in cat.get("aliases", []):
        alias, region = al["alias"], al["region"]
        if region not in known_ids:
            errors.append(f"alias {alias}: unknown region {region}")
        canonical_id = ids_by_alias_key.get(ordinal_ignore_case_key(alias))
        if canonical_id is not None and canonical_id != region:
            errors.append(f"alias {alias!r} -> {region!r} is shadowed by canonical region id {canonical_id!r}")
    if errors:
        for error in errors:
            print(error)
        return 1

    for r in cat["regions"]:
        d = derived(r["id"])
        for k, v in d.items():
            if r.get(k) != v:
                changes.append(f"{r['id']}.{k}: {r.get(k)} -> {v}")
                r[k] = v
        if "noStart" in r and "noStart" not in d:          # marker removed from route_endpoints.json
            changes.append(f"{r['id']}.noStart: {r['noStart']} -> (none)")
            del r["noStart"]
    for change in changes:
        print(change)
    if a.check:
        return 1 if changes else 0
    try:
        data = json.dumps(cat, ensure_ascii=False, indent=2, allow_nan=False) + "\n"
    except ValueError as exc:
        raise SystemExit(f"{CATALOG.relative_to(REPO)}: {exc}") from None
    if a.register_stage is None:
        CATALOG.write_text(data, encoding="utf-8")
    else:
        tmp = CATALOG.with_suffix(".tmp")
        tmp.write_text(data, encoding="utf-8", newline="\n")
        tmp.replace(CATALOG)
    if city_data:
        city.write_text(city_data, encoding="utf-8", newline="\n")
    print(f"wrote {CATALOG.relative_to(REPO)} ({len(ids)} regions)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
