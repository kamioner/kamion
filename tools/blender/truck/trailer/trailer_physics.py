"""Shared trailer geometry and physics contract for export and validation."""

import json
from pathlib import Path

import trailer_build as T

SOURCE = "game/Assets/_Project/Vehicle/Physics/Definitions/Data/curtainsider_tridem_13_6.trailer.json"
DEFINITION = Path(T.G.REPO) / SOURCE
ALLOWED_MISMATCH = {
    "tyre radius: mesh free / physics effective",
    "cargo front z (inner face of the front wall)",
    "cargo height: clear under the top rail",
    "combination length TRAKT + trailer (<= max_artic_length_m)",
}


def read_definition():
    return json.loads(DEFINITION.read_text(encoding="utf-8"))


def read_tyres(trl):
    return [json.loads(DEFINITION.with_name(f"{axle['tireId']}.tire.json").read_text(encoding="utf-8"))
            for axle in trl["axles"]]


def physics_crosscheck(meas, trl, tyre):
    res = {"source": SOURCE}

    cb, lg = trl["cargoBay"], trl["landingGear"]
    clear_rail = T.TOPRAIL_Z - T.FLOOR
    rows = [
        ("kingpin height (dims fifth_wheel_height_m) / kingpinHeight", T.KP_H, trl["kingpinHeight"], 1e-3, ""),
        ("axle 1 z (WHEEL_1x pivot)", T.AXLES[0], trl["axles"][0]["positionZ"], 1e-3, ""),
        ("axle 2 z (WHEEL_2x pivot)", T.AXLES[1], trl["axles"][1]["positionZ"], 1e-3, ""),
        ("axle 3 z (WHEEL_3x pivot)", T.AXLES[2], trl["axles"][2]["positionZ"], 1e-3, ""),
        ("track (wheel pivots)", T.TRACK, trl["axles"][0]["trackWidth"], 1e-3, ""),
        ("wheel centre height (pivot) / tyre radius", T.WC, tyre["radius"], 1e-3, ""),
        ("tyre radius: mesh free / physics effective", round(meas["tyre_r"], 4), tyre["radius"], 1e-3,
         "expected: mesh = free radius 0.536 (ETRTO), physics = rolling radius; flatten in the shader as on the tractor"),
        ("tyre width: mesh / widthM", round(meas["tyre_w"], 4), tyre["widthM"], 0.01, "mesh incl. sidewall bulge"),
        ("landing gear z (LEG pivots)", T.LG["z"], lg["positionZ"], 1e-3, ""),
        ("landing gear half track", T.LG["half_track"], lg["halfTrack"], 1e-3, ""),
        ("landing gear raised foot (mesh foot bottom)", round(meas["foot"], 4), lg["raisedFootY"], 2e-3, ""),
        ("cargo floor height (art floor plane)", T.FLOOR, cb["floorHeight"], 1e-3, ""),
        ("cargo front z (inner face of the front wall)", round(T.Y_FRONT - 0.028, 3), cb["frontZ"], 0.01,
         "art takes the inner face of the 28 mm front wall incl. ribs as the reference"),
        ("cargo length (front wall inner -> door inner)", round(T.Y_FRONT - 0.028 - (T.DOOR_FACE + 0.035), 3),
         cb["length"], 0.02, ""),
        ("cargo width (between curtains)", round(2 * T.CURT_X, 3), cb["width"], 0.04, ""),
        ("cargo height: clear under the top rail", round(clear_rail, 3), cb["height"], 0.02,
         "art measures under the top rail; the earlier physics envelope allowed no room for the roof/top rail"),
        ("body length (front wall -> rear portal)", round(meas["body_length"], 3), 13.6, 0.01, ""),
        ("kingpin -> rear end (96/53/EC <= 12.00)", round(-meas["y_rear"], 3), 12.0, 0.005, ""),
        ("front swing radius (96/53/EC <= 2.04)", round(meas["front_swing"], 3), 2.04, 0.0, "must be <= 2.04"),
        ("body width (<= 2.55)", round(meas["body_width"], 3), 2.55, 0.0, "must be <= 2.55; lamps/stalks excluded"),
        ("overall height (<= 4.00)", round(meas["height"], 3), 4.0, 0.0, "must be <= 4.00"),
        ("tridem mass element centre y / wheel centre", T.WC, trl["massElements"][3]["center"]["y"], 1e-3, ""),
        ("landing gear mass element z", T.LG["z"], trl["massElements"][4]["center"]["z"], 1e-3, ""),
        ("combination length TRAKT + trailer (<= max_artic_length_m)",
         round(T.D("front_overhang_m") + T.D("wheelbase_m") - T.D("fifth_wheel_lead_m") - meas["y_rear"], 3),
         T.D("max_artic_length_m"), 0.0,
         "combination length depends on tractor front overhang, wheelbase and fifth-wheel lead in dims.json; "
         "any correction to tractor dimensions is a lead / vehicle-physics decision"),
    ]
    res["rows"] = []
    for name, art, phys, tol, note in rows:
        if "<=" in name:
            ok = art <= phys + 1e-6
        else:
            ok = abs(art - phys) <= tol + 1e-9
        r = {"item": name, "art": art, "physics": phys, "match": bool(ok)}
        if note:
            r["note"] = note
        res["rows"].append(r)
    return res


def validate_crosscheck(manifest, trl, tyre, errors, notes):
    table = manifest.get("physics_crosscheck")
    if not isinstance(table, dict) or not isinstance(table.get("rows"), list):
        errors.append("missing physics_crosscheck.rows (expected an array)")
        return
    expected = physics_crosscheck(manifest["measured"], trl, tyre)
    if table.get("source") != expected["source"] or "error" in table:
        errors.append(f"physics_crosscheck: expected source {expected['source']} and no export error")

    required = {row["item"]: row for row in expected["rows"]}
    seen = set()
    for row in table["rows"]:
        item = row.get("item") if isinstance(row, dict) else None
        if not isinstance(item, str) or item not in required:
            errors.append(f"physics_crosscheck: unknown row: {item!r}")
            continue
        if item in seen:
            errors.append(f"physics_crosscheck: duplicate row: {item}")
            continue
        seen.add(item)
        current = required[item]
        for field in ("art", "physics", "match"):
            stored = row.get(field)
            valid_type = type(stored) is bool if field == "match" else type(stored) in (int, float)
            if not valid_type or stored != current[field]:
                errors.append(f"physics_crosscheck: {item}: stale {field}: stored {stored!r}, expected {current[field]}")

    for item, current in required.items():
        if item not in seen:
            errors.append(f"physics_crosscheck: missing row: {item}")
        if not current["match"]:
            comparison = f"{item}: art {current['art']} / live physics {current['physics']}"
            if item in ALLOWED_MISMATCH:
                notes.append(f"documented mismatch: {comparison} ({current['note']})")
            else:
                errors.append(f"physics_crosscheck: {comparison}")
    notes.append(f"physics_crosscheck: {len(seen)}/{len(required)} required rows present")
