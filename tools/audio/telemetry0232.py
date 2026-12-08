"""ADR 0232: physics telemetry behind the A/B audio scenes.

The driver timelines in ``scenarios0232/*.json`` are run by the project's own physics runner
(``tools/physics-runner``, the same C# vehicle model the game uses, 100 Hz):

    uv run python telemetry0232.py --refresh      # needs the .NET 8 SDK (dotnet on PATH or DOTNET=...)

which stores the columns the sound needs in ``scenarios0232/telemetry/<id>.csv`` (committed, so the
audio renders and tests run without .NET). Nothing here is a hand-drawn rpm curve: rpm, gear and AMT
shift phases, throttle demand, boost, engine and retarder torques, reservoir pressure and the compressor
state are what the physics produced for the timeline.

``load(name)`` returns the audio inputs exactly as ``TruckAudioController`` / ``EngineAudio`` read them
from the vehicle model (see the property-by-property mapping in ``Frames``).
"""

from __future__ import annotations

import argparse
import csv
import math
import os
import shutil
import subprocess
import tempfile
from dataclasses import dataclass
from decimal import Decimal, InvalidOperation
from pathlib import Path

import numpy as np

import physics_params as pp

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SCEN_DIR = HERE / "scenarios0232"
TELE_DIR = SCEN_DIR / "telemetry"
DT = 0.01  # physics step of the runner

COLUMNS = ["t", "speed_kmh", "throttle_in", "brake_in", "parking_in", "retarder_lever", "throttle_eff", "brake_demand",
           "rpm", "gear", "amt_state", "engine_torque", "boost", "engine_brake_cmd", "engine_brake_torque",
           "retarder_torque", "retarder_power_kw", "air_supply_bar", "compressor_on"]

# AmtState (AmtController.cs)
AMT_IDLE, AMT_LAUNCH, AMT_DRIVE, AMT_TORQUE_RAMP, AMT_NEUTRAL, AMT_SYNC, AMT_ENGAGE = range(7)
SHIFT_STATES = (AMT_TORQUE_RAMP, AMT_NEUTRAL, AMT_SYNC, AMT_ENGAGE)
AMT_STATES = (AMT_IDLE, AMT_LAUNCH, AMT_DRIVE, *SHIFT_STATES)


@dataclass(frozen=True)
class Scene:
    name: str            # file stem of the A/B renders
    scenario: str        # scenario id incl. variant, as the runner names its CSV
    window: tuple[float, float]   # part of the physics run that is rendered [s]
    title: str           # Polish, for the README


SCENES = (
    Scene("1_ruszanie_40t", "a0232_launch_laden@laden40", (0.0, 27.0),
          "Ruszanie z ładunkiem 40 t pod górę 3 %, pełny gaz przez biegi, odpuszczenie gazu, częściowy gaz"),
    Scene("2_biegi_pusty", "a0232_gears@empty", (0.0, 25.0),
          "Przyspieszanie pustym zestawem przez biegi: gaz 55 %, potem 100 %, odpuszczenie, gaz 70 %"),
    Scene("3_zjazd_hamulce_dlugotrwale", "a0232_downhill@laden40", (0.0, 26.0),
          "Zjazd 7 % z 75 km/h, 40 t: wybieg, dźwignia stopień 2, maksimum, zwolnienie, gaz 60 %"),
    Scene("4_postoj_pneumatyka", "a0232_standstill_air@laden40", (32.0, 60.0),
          "Postój 40 t: sprężarka na podwyższonych obrotach, odcięcie regulatora (osuszacz), zwolnienie hamulca "
          "postojowego, ruszenie, zatrzymanie, zaciągnięcie postojowego"),
)


def scene(name: str) -> Scene:
    return next(s for s in SCENES if s.name == name)


def _validate_amt_state(raw: str, source: Path, line: int) -> None:
    # Check the CSV value before floating-point conversion can hide a fraction.
    message = f"{source}:{line}: invalid amt_state {raw!r}, expected an integer code 0–6"
    try:
        value = Decimal(raw)
    except InvalidOperation as error:
        raise ValueError(message) from error
    if "_" in raw or not value.is_finite() or value not in AMT_STATES:
        raise ValueError(message)


# --------------------------------------------------------------------------- refresh (physics runner)
def stage_csv(source: Path, target: Path) -> int:
    with source.open(newline="", encoding="utf-8") as src, target.open("w", newline="\n", encoding="utf-8") as dst:
        rows = csv.reader(src, strict=True)
        header = next(rows, [])
        for column in COLUMNS:
            if header.count(column) != 1:
                raise ValueError(f"{source}: expected exactly one {column!r} column")
        indices = [header.index(column) for column in COLUMNS]
        dst.write(",".join(COLUMNS) + "\n")
        count = 0
        for row in rows:
            if len(row) != len(header):
                raise ValueError(f"{source}:{rows.line_num}: expected {len(header)} fields, got {len(row)}")
            fields = []
            for column, index in zip(COLUMNS, indices):
                if column == "amt_state":
                    _validate_amt_state(row[index], source, rows.line_num)
                try:
                    value = float(row[index])
                except ValueError as error:
                    raise ValueError(f"{source}:{rows.line_num}: invalid number in {column!r}") from error
                if not math.isfinite(value):
                    raise ValueError(f"{source}:{rows.line_num}: non-finite number in {column!r}")
                fields.append(f"{value:.6g}")
            dst.write(",".join(fields) + "\n")
            count += 1
        if not count:
            raise ValueError(f"{source}: no telemetry rows")
        return count


def refresh() -> None:
    dotnet = os.environ.get("DOTNET") or shutil.which("dotnet")
    if not dotnet:
        raise SystemExit("dotnet (.NET 8 SDK) not found: set DOTNET=<path to dotnet> or use the committed telemetry")
    TELE_DIR.mkdir(parents=True, exist_ok=True)
    # Stay on the destination volume and reserve the set for this refresh.
    work = TELE_DIR / ".refresh"
    work.mkdir()
    cleanup = True
    try:
        staged = work / "staged"
        staged.mkdir()
        published_counts = {}
        with tempfile.TemporaryDirectory(dir=work) as tmp:
            cmd = [dotnet, "run", "--project", str(ROOT / "tools" / "physics-runner" / "Runner"), "-c", "Release", "--",
                   "--scenarios", str(SCEN_DIR), "--no-multi", "--out", tmp]
            subprocess.run(cmd, check=True, env={**os.environ, "DOTNET_CLI_TELEMETRY_OPTOUT": "1"})
            for sc in SCENES:
                name = f"{sc.scenario.replace('@', '_')}.csv"
                published_counts[name] = stage_csv(Path(tmp) / f"{sc.scenario}.csv", staged / name)
                _window_mask(sc, read_csv(sc.scenario, directory=staged)["t"])

        backups = work / "backups"
        backups.mkdir()
        for name in published_counts:
            target = TELE_DIR / name
            if target.exists():
                shutil.copyfile(target, backups / name)

        published = []
        try:
            for name in published_counts:
                os.replace(staged / name, TELE_DIR / name)
                published.append(name)
        except (OSError, KeyboardInterrupt) as error:
            for name in reversed(published):
                target = TELE_DIR / name
                backup = backups / name
                try:
                    if backup.exists():
                        os.replace(backup, target)
                    else:
                        target.unlink()
                except OSError as rollback_error:
                    cleanup = False
                    error.add_note(f"Could not restore {target}: {rollback_error}")
            if not cleanup:
                error.add_note(f"Refresh blocked pending recovery. Recovery files kept at {work}")
            raise

        for name, count in published_counts.items():
            print(f"{TELE_DIR / name}: {count} rows")
    finally:
        if cleanup:
            shutil.rmtree(work)


# --------------------------------------------------------------------------- audio inputs
@dataclass
class Frames:
    """Audio inputs per physics step (100 Hz), named after what the game reads.

    rpm          Engine.Rpm
    load         Engine.LastLoad, recovered exactly from the logged net torque:
                 LastTorque = full(rpm) * LastLoad - (drag(rpm) + EngineBrakeTorque)   (Engine.ComputeTorque)
    throttle     VehicleModel.ThrottleDemand (telemetry column throttle_eff)
    boost        Engine.Boost
    engine_brake TruckAudioController.EngineBrake: Engine.EngineBrakeState, muted while the AMT is mid-shift.
                 The state is recovered from EngineBrakeTorque / (EngineBrakeTotal(rpm) - drag(rpm)).
    ebrake_state the unmuted actuator state (DrivelineSfx reads it), ebrake_cmd = EngineBrakeCommand > 0.01
    speed        |SpeedForward| [m/s]
    retarder_fill  Retarder.Fill, recovered from torque / available torque; retarder_power [W] = Retarder.Power
    brake        BrakeDemand, park = Input.ParkingBrake, compressor = Air.CompressorLoaded, amt = Amt.State
    """
    t: np.ndarray
    rpm: np.ndarray
    load: np.ndarray
    throttle: np.ndarray
    boost: np.ndarray
    engine_brake: np.ndarray
    ebrake_state: np.ndarray
    ebrake_cmd: np.ndarray
    speed: np.ndarray
    retarder_fill: np.ndarray
    retarder_power: np.ndarray
    brake: np.ndarray
    park: np.ndarray
    compressor: np.ndarray
    amt: np.ndarray
    gear: np.ndarray
    air_supply: np.ndarray
    lever: np.ndarray

    def __len__(self) -> int:
        return len(self.t)


def read_csv(scenario: str, *, directory: Path | None = None) -> dict[str, np.ndarray]:
    path = (TELE_DIR if directory is None else directory) / f"{scenario.replace('@', '_')}.csv"
    with path.open(encoding="utf-8") as source:
        next(source, None)  # header
        if not any(line.strip() for line in source):
            return {column: np.empty(0) for column in COLUMNS}
        source.seek(0)
        header_line = next(source).strip().lstrip("#").partition("#")[0]
        header = [column.strip() for column in header_line.split(",")]
        if header.count("amt_state") != 1:
            raise ValueError(f"{path}: expected exactly one 'amt_state' column")
        index = header.index("amt_state")
        for line_num, line in enumerate(source, start=2):
            # Match genfromtxt's unquoted fields and inline comments.
            fields = line.partition("#")[0].strip()
            if not fields:
                continue
            row = fields.split(",")
            raw = row[index] if index < len(row) else ""
            _validate_amt_state(raw, path, line_num)
        source.seek(0)
        data = np.genfromtxt(source, delimiter=",", names=True, ndmin=1)
    return {n: np.asarray(data[n], dtype=float) for n in data.dtype.names}


def retarder_available_torque(shaft_rpm):
    """RetarderDefinition: torque ~ shaft speed^2 up to fullTorqueShaftRpm, capped by the power limit [N m]."""
    r = pp.vehicle()["retarder"]
    shaft_rpm = np.asarray(shaft_rpm, dtype=float)
    w = shaft_rpm * 2 * np.pi / 60.0
    t = r["maxTorqueNm"] * np.minimum(1.0, (shaft_rpm / r["fullTorqueShaftRpm"]) ** 2)
    return np.where(w > 1e-3, np.minimum(t, r["maxPowerKW"] * 1000.0 / np.maximum(w, 1e-3)), t)


def _window_mask(sc: Scene, times: np.ndarray) -> np.ndarray:
    start, end = sc.window
    # Six significant digits preserve the centisecond grid in these CSV windows.
    tolerance = 1e-9
    mask = (times >= start - tolerance) & (times < end + DT - tolerance)
    t = times[mask]
    # The runner records its first sample after the first physics step.
    expected_start = max(start, DT)
    if not t.size or not np.allclose((t[0], t[-1]), (expected_start, end), rtol=0, atol=tolerance):
        actual = f"[{t[0]:.12g}, {t[-1]:.12g}] s" if t.size else "empty"
        raise ValueError(f"{sc.scenario}: expected [{expected_start:.12g}, {end:.12g}] s, actual {actual}")
    expected_times = expected_start + np.arange(t.size) * DT
    mismatches = np.flatnonzero(~np.isclose(t, expected_times, rtol=0, atol=tolerance))
    if mismatches.size:
        first = mismatches[0]
        raise ValueError(
            f"{sc.scenario}: expected 100 Hz sample at {expected_times[first]:.12g} s, "
            f"got {t[first]:.12g} s"
        )
    return mask


def load(name: str) -> Frames:
    sc = scene(name)
    c = read_csv(sc.scenario)
    mask = _window_mask(sc, c["t"])
    c = {k: v[mask] for k, v in c.items()}
    rpm = c["rpm"]
    amt = c["amt_state"].astype(int)
    eb_extra = np.maximum(pp.engine_brake_extra(rpm), 1.0)
    state = np.clip(c["engine_brake_torque"] / eb_extra, 0.0, 1.0)
    speed = np.abs(c["speed_kmh"]) / 3.6
    shaft = pp.shaft_rpm(speed)
    fill = np.clip(c["retarder_torque"] / np.maximum(retarder_available_torque(shaft), 1.0), 0.0, 1.0)
    return Frames(
        t=c["t"] - sc.window[0],
        rpm=rpm,
        load=pp.load_from_torque(rpm, c["engine_torque"], c["engine_brake_torque"]),
        throttle=np.clip(c["throttle_eff"], 0.0, 1.0),
        boost=np.clip(c["boost"], 0.0, 1.0),
        engine_brake=np.where(np.isin(amt, SHIFT_STATES), 0.0, state),
        ebrake_state=state,
        ebrake_cmd=c["engine_brake_cmd"] > 0.01,
        speed=speed,
        retarder_fill=fill,
        retarder_power=c["retarder_power_kw"] * 1000.0,
        brake=c["brake_demand"],
        park=c["parking_in"] > 0.5,
        compressor=c["compressor_on"] > 0.5,
        amt=amt,
        gear=c["gear"].astype(int),
        air_supply=c["air_supply_bar"],
        lever=c["retarder_lever"].astype(int),
    )


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--refresh", action="store_true", help="re-run the physics runner and rewrite the telemetry CSVs")
    args = ap.parse_args()
    if args.refresh:
        refresh()
    for sc in SCENES:
        f = load(sc.name)
        shifts = int(np.sum((f.amt[1:] == AMT_NEUTRAL) & (f.amt[:-1] != AMT_NEUTRAL)))
        print(f"{sc.name}: {len(f) * DT:.1f} s, rpm {f.rpm.min():.0f}-{f.rpm.max():.0f}, load {f.load.min():.2f}-{f.load.max():.2f}, "
              f"boost max {f.boost.max():.2f}, shifts {shifts}, engine brake max {f.engine_brake.max():.2f}, "
              f"retarder max {f.retarder_power.max() / 1000:.0f} kW, air {f.air_supply.min():.2f}-{f.air_supply.max():.2f} bar")


if __name__ == "__main__":
    main()
