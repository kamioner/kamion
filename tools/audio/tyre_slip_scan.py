"""ADR 0145: where does the tyre squeal switch on? Reads physics-runner telemetry CSVs (per-wheel transient slip ratio
kappa' and slip angle alpha', the same WheelState fields TruckAudioController reads) and evaluates the audio mapping
before (LayerMath.SquealGain on the worst combined slip of all wheels) and after (scrub from the trailer / tandem
lateral slip at low speed, squeal from the tractor and any coupled trailer with a speed gate).

Run:
  dotnet run -c Release --project tools/physics-runner/Runner -- --scenarios artifacts/tyre-scrub/scenarios \
      --out artifacts/tyre-scrub/runner --no-multi
  cd tools/audio; uv run python tyre_slip_scan.py ../../artifacts/tyre-scrub/runner [--out table.md]

The python mirror of the C# mapping lives here (scrub_gain / squeal_gain_v2); TyreScrubTests pin the same numbers.
Invalid telemetry is reported on stderr. The table keeps valid runs and the CLI exits with status 1.
"""
from __future__ import annotations

import argparse
import csv
import math
import sys
from collections import Counter
from pathlib import Path

import numpy as np

KAPPA_REF, ALPHA_REF = 0.12, 0.10          # LayerMath (unchanged)
REQUIRED_TRACE_FIELDS = ("v_fwd", "articulation_deg")
REQUIRED_WHEEL_FIELDS = ("_alpha_deg", "_fz", "_slip")
CONTACT_FIELD = "_contact"


class TelemetryError(ValueError):
    """Trace telemetry cannot be used to calculate the gains."""


def wheel_names(fieldnames: list[str]) -> list[str]:
    # The runner exports kingpin load alongside the separate per-wheel loads.
    names = list(dict.fromkeys(
        field[:-len(suffix)]
        for field in fieldnames if field != "kingpin_fz"
        for suffix in (*REQUIRED_WHEEL_FIELDS, CONTACT_FIELD)
        if field.endswith(suffix) and len(field) > len(suffix)
    ))
    if not names:
        raise TelemetryError("missing wheel telemetry columns (expected <wheel>_alpha_deg, <wheel>_fz, <wheel>_slip)")
    columns = set(fieldnames)
    missing = [name + field for name in names for field in REQUIRED_WHEEL_FIELDS if name + field not in columns]
    if missing:
        raise TelemetryError("missing required wheel columns: " + ", ".join(missing))
    return names


def telemetry_value(row: dict, column: str, sample: int, value_label: str = "wheel value") -> float:
    try:
        value = float(row[column])
        if math.isfinite(value):
            return value
    except (TypeError, ValueError):
        pass
    raise TelemetryError(f"data row {sample}: missing or invalid {value_label} in {column}")


def smooth01(x: float) -> float:
    x = min(max(x, 0.0), 1.0)
    return x * x * (3 - 2 * x)


def combined(kappa: float, alpha: float) -> float:
    return math.hypot(kappa / KAPPA_REF, alpha / ALPHA_REF)


# --- before (ADR 0007 .. 0142) ---
def squeal_gain_v1(s: float, v: float) -> float:
    if v < 1.5:
        return 0.0
    return smooth01((s - 0.8) / 0.6) * min(max((v - 1.5) / 2.5, 0.0), 1.0)


# --- after (ADR 0145), mirror of LayerMath.ScrubGain / SquealGain ---
SCRUB_A0_DEG, SCRUB_A1_DEG = 1.0, 5.0       # trailer/tandem lateral slip: onset, full
SCRUB_V_ON, SCRUB_V_FULL, SCRUB_V_OFF0, SCRUB_V_OFF1 = 0.3, 1.2, 6.0, 11.0   # m/s
SQUEAL_ON, SQUEAL_FULL = 1.3, 2.0           # combined slip (norm.), above the steady low-speed tandem scrub
SQUEAL_V0, SQUEAL_V1 = 5.0, 9.0             # m/s (18 / 32 km/h)


def scrub_gain(alpha_deg: float, v: float) -> float:
    a = smooth01((alpha_deg - SCRUB_A0_DEG) / (SCRUB_A1_DEG - SCRUB_A0_DEG))
    on = smooth01((v - SCRUB_V_ON) / (SCRUB_V_FULL - SCRUB_V_ON))
    off = 1.0 - smooth01((v - SCRUB_V_OFF0) / (SCRUB_V_OFF1 - SCRUB_V_OFF0))
    return a * on * off


def squeal_gain_v2(s: float, v: float) -> float:
    return smooth01((s - SQUEAL_ON) / (SQUEAL_FULL - SQUEAL_ON)) * smooth01((v - SQUEAL_V0) / (SQUEAL_V1 - SQUEAL_V0))


def scan(path: Path) -> dict:
    with path.open(newline="", encoding="utf-8-sig") as f:
        reader = csv.reader(f)
        fieldnames = next(reader, [])
        columns = Counter(fieldnames)
        missing = [field for field in REQUIRED_TRACE_FIELDS if field not in columns]
        if missing:
            raise TelemetryError("missing required telemetry columns: " + ", ".join(missing))
        names = wheel_names(fieldnames)
        used_columns = {*REQUIRED_TRACE_FIELDS, "coupled"}
        used_columns.update(name + suffix for name in names for suffix in (*REQUIRED_WHEEL_FIELDS, CONTACT_FIELD))
        duplicates = [field for field, count in columns.items() if count > 1 and field in used_columns]
        if duplicates:
            raise TelemetryError("duplicate telemetry columns: " + ", ".join(duplicates))
        rows = []
        field_count = len(fieldnames)
        for sample, values in enumerate((record for record in reader if record), start=1):
            if len(values) != field_count:
                raise TelemetryError(f"data row {sample}: expected {field_count} fields, found {len(values)}")
            rows.append(dict(zip(fieldnames, values)))
    if not rows:
        raise TelemetryError("missing wheel telemetry samples")
    # Older traces identify the combination by its trailer wheel columns.
    has_trailer_wheels = any(nm.startswith("T_") for nm in names)
    start = int(len(rows) * 0.6)                   # steady state: last 40 %
    tail = rows[start:]
    speeds = []
    articulation_angles = []
    worst = {"tractor": 0.0, "trailer": 0.0}
    alpha_max = {"tractor": 0.0, "trailer": 0.0}
    per_wheel = {}
    g1 = g_scrub = g_sq2 = 0.0
    for sample, r in enumerate(tail, start=start + 1):
        vv = abs(telemetry_value(r, "v_fwd", sample, "telemetry value"))
        speeds.append(vv)
        articulation_angles.append(abs(telemetry_value(r, "articulation_deg", sample, "telemetry value")))
        coupled = has_trailer_wheels
        if "coupled" in columns:
            coupled = telemetry_value(r, "coupled", sample, "coupling state") >= 0.5
        s_tractor = s_trailer = 0.0
        a_trl = a_tr = 0.0   # a_tr: max |alpha| over ALL tractor wheels (GR-P, like TruckAudioController.Accumulate)
        for nm in names:
            a = abs(telemetry_value(r, nm + "_alpha_deg", sample))
            k = abs(telemetry_value(r, nm + "_slip", sample))
            load = telemetry_value(r, nm + "_fz", sample)
            contact_column = nm + CONTACT_FIELD
            contact = telemetry_value(r, contact_column, sample) if contact_column in columns else 1.0
            if contact < 0.5 or load <= 0:
                continue
            s = combined(k, math.radians(a))
            per_wheel[nm] = max(per_wheel.get(nm, 0.0), a)
            grp = "trailer" if nm.startswith("T_") else "tractor"
            worst[grp] = max(worst[grp], s)
            alpha_max[grp] = max(alpha_max[grp], a)
            if grp == "trailer":
                s_trailer = max(s_trailer, s)
                a_trl = max(a_trl, a)
            else:
                s_tractor = max(s_tractor, s)
                a_tr = max(a_tr, a)
        s_all = max(s_tractor, s_trailer)
        g1 += squeal_gain_v1(s_all, vv)
        a_scrub = a_trl if coupled else a_tr   # solo: every tractor wheel with contact and Fz>0, as in the game
        g_scrub += scrub_gain(a_scrub, vv)
        g_sq2 += squeal_gain_v2(s_all if coupled else s_tractor, vv)
    m = len(tail)
    out = {"id": path.stem, "v_kmh": float(np.mean(speeds) * 3.6), "art_deg": float(np.mean(articulation_angles))}
    out.update(worst_tractor=worst["tractor"], worst_trailer=worst["trailer"], alpha_tractor=alpha_max["tractor"],
               alpha_trailer=alpha_max["trailer"], squeal_v1=g1 / m, scrub_v2=g_scrub / m, squeal_v2=g_sq2 / m, wheels=per_wheel)
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("dir")
    ap.add_argument("--out", default=None, help="write the table here")
    a = ap.parse_args()
    lines = ["| run | v km/h | artic. deg | max alpha tractor / trailer deg | combined slip (norm.) tractor / trailer | "
             "squeal before | scrub after | squeal after |", "|---|---|---|---|---|---|---|---|"]
    status = 0
    for p in sorted(Path(a.dir).glob("*.csv")):
        try:
            r = scan(p)
        except TelemetryError as exc:
            print(f"{p}: {exc}", file=sys.stderr)
            status = 1
            continue
        lines.append(f"| {r['id']} | {r['v_kmh']:.1f} | {r['art_deg']:.1f} | {r['alpha_tractor']:.2f} / {r['alpha_trailer']:.2f} | "
                     f"{r['worst_tractor']:.2f} / {r['worst_trailer']:.2f} | {r['squeal_v1']:.2f} | {r['scrub_v2']:.2f} | {r['squeal_v2']:.2f} |")
        lines.append("|  wheels max alpha | " + ", ".join(f"{k} {v:.1f}" for k, v in r["wheels"].items()) + " |||||||")
    txt = "\n".join(lines)
    print(txt)
    if a.out:
        Path(a.out).write_text(txt + "\n", encoding="utf-8")
    return status


if __name__ == "__main__":
    sys.exit(main())
