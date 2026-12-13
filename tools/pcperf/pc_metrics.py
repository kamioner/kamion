#!/usr/bin/env python3
"""Raport pomiaru PC (ADR 0266) z katalogu runu playera Windows.

Wejście (katalog z `scripts/pc-metrics.ps1` albo sam `-metrics <dir>` playera):
  run.json     — `PcFrameMetricsRecorder` (format "kamion/pc-metrics/1"): sprzęt, ekran, tier, ładowania, percentyle z gry
  frames.csv   — `frame,t_s,frame_ms,cpu_main_ms,gpu_ms,draw_calls,batches,setpass,tris,gc_count,scene`
  memory.csv   — `t_s,allocated_mb,reserved_mb,mono_used_mb,mono_heap_mb,gfx_driver_mb,gc_count` (opcjonalny)
  process.csv  — `t_s,working_set_mb,private_mb,gpu_dedicated_mb,gpu_shared_mb,gpu_temp_c,gpu_util_pct`
                 (opcjonalny, z liczników Windows / nvidia-smi w pc-metrics.ps1; puste pole = brak danych)
  pc-metrics-meta.json — wynik procesu z wrappera (opcjonalny dla diagnozy; wymagany do zaliczenia bramki)

Wyjście: `<dir>/pc-report.json` i `<dir>/pc-report.md`; porównanie z budżetem klasy z `budgets/pc-budgets.json`.
Rodzaj pomiaru (`measurement_kind`, D76): `reference` / `emulation` / `informational` wg `budgets/pc-machines.json`;
`gate_eligible` = PASS, potwierdzony kod procesu 0 i (reference albo emulation ze zgodną konfiguracją klasy).
Kod wyjścia: 0 = w budżecie (PASS / INCOMPLETE bez FAIL), 1 = poza budżetem (FAIL), 2 = pomiar nieważny lub brak danych.

Percentyle: nearest rank (rank = ceil(p·n), jak `FrameTimeStats`, `PcMetricsMath` i scripts/device-metrics.ps1).
Tylko biblioteka standardowa:  uv run --no-project python tools/pcperf/pc_metrics.py <dir> --class zalecany
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import math
import sys
from dataclasses import dataclass
from decimal import Decimal, InvalidOperation
from itertools import groupby
from pathlib import Path
from typing import Any

REGION_CATALOG = Path(__file__).resolve().parents[2] / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
TARGET_SCENE_MIN_SHARE = 0.90  # WORKING_VALUE, ADR 0266 / B-251

RUN_FORMAT = "kamion/pc-metrics/1"
PROCESS_META_NAME = "pc-metrics-meta.json"
REPORT_INPUTS = ("run.json", "frames.csv", "memory.csv", "process.csv", PROCESS_META_NAME, "Player.log")
BUDGET_FORMAT = "kamion/pc-budgets/1"
MACHINES_FORMAT = "kamion/pc-machines/1"
FRAMES_HEADER = ["frame", "t_s", "frame_ms", "cpu_main_ms", "gpu_ms", "draw_calls", "batches", "setpass", "tris", "gc_count", "scene"]
MEMORY_HEADER = ["t_s", "allocated_mb", "reserved_mb", "mono_used_mb", "mono_heap_mb", "gfx_driver_mb", "gc_count"]
PROCESS_HEADER = ["t_s", "working_set_mb", "private_mb", "gpu_dedicated_mb", "gpu_shared_mb", "gpu_temp_c", "gpu_util_pct"]
REPORT_THRESHOLDS_MS = (16.7, 33.3, 50.0, 66.7, 100.0)
TIMESTAMP_RESOLUTION_S = 0.0001  # t_s zapisane jako F4
MAX_UNEXPLAINED_GAP_S = 1.0  # WORKING_VALUE: zegar Update i frame_ms mogą się różnić
DEFAULT_BUDGET = Path(__file__).resolve().parent / "budgets" / "pc-budgets.json"
DEFAULT_MACHINES = Path(__file__).resolve().parent / "budgets" / "pc-machines.json"
MEASUREMENT_KINDS = ("reference", "emulation", "informational")

EXIT_OK, EXIT_FAIL, EXIT_INVALID = 0, 1, 2


class FormatError(ValueError):
    """Nieprawidłowy format lub dane wejściowe."""


class AmbiguousPlayerMetadata(FormatError):
    """Wrapper powtórzył pole wyniku procesu."""


class AmbiguousWarmup(FormatError):
    """Run zawiera niejednoznaczną deklarację rozgrzewki."""


class InvalidCsvWidth(FormatError):
    """Rekord pomiaru ma inną liczbę pól niż nagłówek."""


class _JsonObject(dict):
    """Zachowuje poprzednie wartości powtórzonych pól na każdym poziomie JSON."""

    def __init__(self, pairs: list[tuple[str, Any]]):
        super().__init__()
        self.duplicate_fields: dict[str, list[Any]] = {}
        for field, value in pairs:
            if field in self:
                self.duplicate_fields.setdefault(field, []).append(self[field])
            self[field] = value


# ---------------------------------------------------------------- statystyka


def nearest_rank(sorted_values: list[float], p: float) -> float | None:
    """Percentyl nearest-rank z posortowanej rosnąco listy; None dla pustej."""
    n = len(sorted_values)
    if n == 0:
        return None
    rank = math.ceil(p * n - 1e-9)
    rank = max(1, min(n, rank))
    return sorted_values[rank - 1]


def summarize(values: list[float]) -> dict[str, Any] | None:
    """p50/p95/p99/max/mean dla listy (dowolna kolejność); None dla pustej."""
    if not values:
        return None
    s = sorted(values)
    return {
        "samples": len(s),
        "p50": nearest_rank(s, 0.50),
        "p95": nearest_rank(s, 0.95),
        "p99": nearest_rank(s, 0.99),
        "max": s[-1],
        "mean": sum(s) / len(s),
    }


def slope_per_minute(ts: list[float], ys: list[float]) -> float | None:
    """Nachylenie prostej MNK [jednostka/min] (trend pamięci = podejrzenie wycieku); None przy < 3 punktach."""
    n = len(ts)
    if n < 3:
        return None
    mt, my = sum(ts) / n, sum(ys) / n
    den = sum((t - mt) ** 2 for t in ts)
    if den <= 0:
        return None
    return 60.0 * sum((t - mt) * (y - my) for t, y in zip(ts, ys)) / den


# ---------------------------------------------------------------- wczytywanie


def file_sha256(path: Path) -> str | None:
    try:
        with path.open("rb") as source:
            digest = hashlib.sha256()
            for block in iter(lambda: source.read(1024 * 1024), b""):
                digest.update(block)
            return digest.hexdigest()
    except FileNotFoundError:
        return None


def report_input_hashes(directory: Path) -> dict[str, str | None]:
    return {name: file_sha256(directory / name) for name in REPORT_INPUTS}


def _read_csv(path: Path, header: list[str]) -> list[dict[str, str]]:
    with path.open(newline="", encoding="utf-8-sig") as f:
        reader = csv.reader(f)
        got = next(reader, [])
        if got != header:
            raise FormatError(f"{path.name}: nagłówek {got} != oczekiwany {header}")
        rows = []
        expected_width = len(header)
        line = reader.line_num + 1
        for row in reader:
            if row:
                if len(row) != expected_width:
                    raise InvalidCsvWidth(
                        f"{path.name}: wiersz {line}: oczekiwano {expected_width} pól, otrzymano {len(row)}"
                    )
                rows.append(dict(zip(header, row)))
            line = reader.line_num + 1
        return rows


def _num(s: str | None) -> float | None:
    if s is None:
        return None
    s = s.strip()
    if s == "":
        return None
    v = float(s)
    return v if math.isfinite(v) else None


@dataclass
class Run:
    run: dict[str, Any]
    frames: list[dict[str, float]]
    memory: list[dict[str, float | None]]
    process: list[dict[str, float | None]]
    player_exit_code: int | None = None
    player_timed_out: bool = False
    expected_scene: str | None = None
    transition_scenes: tuple[str, ...] = ()
    stream_route_events: tuple[str, ...] = ()
    declared_process_samples: int | None = None


def load_run(directory: Path, expected_scene: str | None = None,
             transition_scenes: list[str] | None = None) -> Run:
    player_exit_code = None
    player_timed_out = False
    declared_process_samples = None
    meta_path = directory / PROCESS_META_NAME
    try:
        meta = json.loads(meta_path.read_text(encoding="utf-8-sig"), object_pairs_hook=_JsonObject)
    except FileNotFoundError:
        pass
    except ValueError as exc:
        raise FormatError(f"{meta_path.name}: {exc}") from exc
    else:
        if isinstance(meta, _JsonObject):
            duplicates = meta.duplicate_fields.keys() & {"playerExitCode", "playerTimedOut"}
            if duplicates:
                fields = ", ".join(sorted(duplicates))
                raise AmbiguousPlayerMetadata(f"{meta_path.name}: powtórzone pola wyniku procesu: {fields}")
        if not isinstance(meta, dict) or type(meta.get("playerExitCode")) is not int:
            raise FormatError(f"{meta_path.name}: playerExitCode musi być liczbą całkowitą")
        player_exit_code = meta["playerExitCode"]
        # Starszy wrapper zapisywał timeout jako -1 bez osobnego pola.
        player_timed_out = meta.get("playerTimedOut", player_exit_code == -1)
        if type(player_timed_out) is not bool:
            raise FormatError(f"{meta_path.name}: playerTimedOut musi być wartością logiczną")
        if "processSamples" in meta:
            declared_process_samples = meta["processSamples"]
            if type(declared_process_samples) is not int or declared_process_samples < 0:
                raise FormatError(f"{meta_path.name}: processSamples musi być nieujemną liczbą całkowitą")
        args = meta.get("arguments", [])
        if not isinstance(args, list) or not all(isinstance(arg, str) for arg in args):
            raise FormatError("pc-metrics-meta.json: arguments musi być tablicą tekstów")
        flags = [i for i, arg in enumerate(args) if arg.casefold() == "-scene"]
        if flags:
            i = flags[0] + 1
            if len(flags) != 1 or i == len(args) or args[i].startswith("-") or not args[i].strip():
                raise FormatError("pc-metrics-meta.json: wymagany jeden argument -scene z nazwą celu")
            if expected_scene is not None and expected_scene.casefold() != args[i].casefold():
                raise FormatError(f"--expect-scene {expected_scene!r} koliduje z -scene {args[i]!r}")
            expected_scene = args[i]
        if transition_scenes is None:
            transition_scenes = meta.get("transitionScenes", [])
    run_path = directory / "run.json"
    if not run_path.exists():
        raise FileNotFoundError(f"brak {run_path}")
    run = json.loads(run_path.read_text(encoding="utf-8-sig"), object_pairs_hook=_JsonObject)
    if run.get("format") != RUN_FORMAT:
        raise FormatError(f"run.json: format {run.get('format')!r} != {RUN_FORMAT!r}")
    options = run.get("options")
    previous_options = run.duplicate_fields.get("options")
    if previous_options and any(
        isinstance(entry, dict) and "warmupSeconds" in entry
        for entry in [*previous_options, options]
    ):
        raise AmbiguousWarmup(f"{run_path}: powtórzone pole options zawierające options.warmupSeconds")
    if isinstance(options, _JsonObject) and "warmupSeconds" in options.duplicate_fields:
        raise AmbiguousWarmup(f"{run_path}: powtórzone pole options.warmupSeconds")
    if transition_scenes is not None and (
        not isinstance(transition_scenes, list)
        or not all(isinstance(name, str) and name.strip() for name in transition_scenes)
    ):
        raise FormatError("transitionScenes musi być tablicą nazw scen")
    if expected_scene is not None and not expected_scene.strip():
        raise FormatError("pusta nazwa sceny docelowej")
    if transition_scenes and expected_scene is None:
        raise FormatError("sceny przejściowe wymagają deklaracji sceny docelowej")
    frames: list[dict[str, float]] = []
    fp = directory / "frames.csv"
    if fp.exists():
        previous_t = 0.0
        previous_gc = 0
        for line, row in enumerate(_read_csv(fp, FRAMES_HEADER), start=2):
            frame = {}
            location = f"{fp.name}: wiersz {line}"
            for column in FRAMES_HEADER:
                try:
                    frame[column] = float(row[column])
                except (TypeError, ValueError) as e:
                    raise FormatError(f"{location}: {column} nie jest liczbą: {row[column]!r}") from e
            ms = frame["frame_ms"]
            if not math.isfinite(ms) or ms <= 0:
                raise FormatError(f"{location}: frame_ms musi być skończony i dodatni, otrzymano {ms}")
            t = frame["t_s"]
            if not math.isfinite(t) or t < 0:
                raise FormatError(f"{location}: t_s musi być skończony i nieujemny, otrzymano {t}")
            # Recorder zaokrągla t_s do czterech miejsc po przecinku.
            if t < previous_t:
                raise FormatError(f"{location}: t_s cofnął się z {previous_t} do {t}")
            scene = frame["scene"]
            if not scene.is_integer() or not 0 <= scene <= 255:
                raise FormatError(f"{location}: scene musi być indeksem od 0 do 255, otrzymano {scene}")
            # Sprawdź zapis dokładnie, bo float może zaokrąglić ułamek do liczby całkowitej.
            raw_gc = row["gc_count"]
            try:
                gc = Decimal(raw_gc)
            except InvalidOperation as e:
                raise FormatError(f"{location}: gc_count nie jest liczbą: {raw_gc!r}") from e
            if not math.isfinite(frame["gc_count"]) or gc < 0 or gc != gc.to_integral_value():
                raise FormatError(f"{location}: gc_count musi być skończoną, nieujemną liczbą całkowitą, otrzymano {raw_gc!r}")
            gc_count = int(gc)
            if gc_count < previous_gc:
                raise FormatError(f"{location}: gc_count cofnął się z {previous_gc} do {gc_count}")
            frame["gc_count"] = gc_count
            frames.append(frame)
            previous_t = t
            previous_gc = gc_count
    memory = []
    mp = directory / "memory.csv"
    if mp.exists():
        memory = [{k: _num(row[k]) for k in MEMORY_HEADER} for row in _read_csv(mp, MEMORY_HEADER)]
    process = []
    pp = directory / "process.csv"
    if pp.exists():
        checked_columns = ("private_mb", "gpu_dedicated_mb")
        for line, row in enumerate(_read_csv(pp, PROCESS_HEADER), start=2):
            sample = {}
            for column in checked_columns:
                raw = row[column]
                try:
                    value = _num(raw)
                except ValueError:
                    value = None
                if raw and raw.strip() and (value is None or value < 0):
                    raise FormatError(
                        f"{pp.name}: wiersz {line}: {column} musi być skończoną, nieujemną liczbą, "
                        f"otrzymano {raw!r}"
                    )
                sample[column] = value
            sample.update({k: _num(row[k]) for k in PROCESS_HEADER if k not in checked_columns})
            process.append(sample)
    stream_events = ()
    log_path = directory / "Player.log"
    if log_path.is_file():
        with log_path.open(encoding="utf-8-sig", errors="replace") as log:
            stream_events = tuple(line.strip() for line in log if line.startswith("[STREAM] route continued "))
    return Run(run, frames, memory, process, player_exit_code, player_timed_out,
               expected_scene, tuple(transition_scenes or ()), stream_events,
               declared_process_samples=declared_process_samples)


def load_budget(path: Path) -> dict[str, Any]:
    b = json.loads(path.read_text(encoding="utf-8"))
    if b.get("format") != BUDGET_FORMAT:
        raise FormatError(f"{path.name}: format {b.get('format')!r} != {BUDGET_FORMAT!r}")
    return b


def load_machines(path: Path) -> dict[str, Any]:
    """Maszyny pomiarowe (D76). Sprawdza strukturę, bo literówka w pliku po cichu zmieniłaby wynik bramki."""
    m = json.loads(path.read_text(encoding="utf-8"))
    if m.get("format") != MACHINES_FORMAT:
        raise FormatError(f"{path.name}: format {m.get('format')!r} != {MACHINES_FORMAT!r}")
    for kind in ("reference", "emulation"):
        if not isinstance(m.get(kind), list):
            raise FormatError(f"{path.name}: '{kind}' musi być listą")
        for e in m[kind]:
            if not e.get("id") or not isinstance(e.get("match"), dict) or not e["match"]:
                raise FormatError(f"{path.name}: wpis {kind} bez 'id' albo pustego 'match'")
            unknown = set(e["match"]) - set(MATCH_KEYS)
            if unknown:
                raise FormatError(f"{path.name}: {e['id']}: nieznane klucze match {sorted(unknown)}")
            if not isinstance(e.get("classes"), (dict, list)) or not e["classes"]:
                raise FormatError(f"{path.name}: {e['id']}: brak 'classes'")
            if kind == "emulation":
                if not isinstance(e["classes"], dict):
                    raise FormatError(f"{path.name}: {e['id']}: 'classes' emulacji musi być obiektem klasa -> konfiguracja")
                for cname, cfg in e["classes"].items():
                    missing = [k for k in EMULATION_KEYS if k not in cfg]
                    if missing:
                        raise FormatError(f"{path.name}: {e['id']}/{cname}: brak {missing}")
    return m


# ---------------------------------------------------------------- analiza


def _peak(rows: list[dict[str, float | None]], key: str) -> float | None:
    vals = [r[key] for r in rows if r.get(key) is not None and r[key] >= 0]
    return max(vals) if vals else None


def expected_scene_names(token: str) -> list[str]:
    """Rozpoznaj identyfikatory i aliasy RegionCatalog oraz bezpośrednią nazwę sceny."""
    catalog = json.loads(REGION_CATALOG.read_text(encoding="utf-8-sig"))
    key = token.strip().lower()
    ids = {region["id"] for region in catalog["regions"]}
    aliases = {entry["alias"].lower(): entry["region"] for entry in catalog["aliases"]}
    region = key if key in ids else aliases.get(key)
    if region is None and f"bialystok-{key}" in ids:
        region = f"bialystok-{key}"
    if region == "bialystok-industrial-c" or key == "worldc":
        return ["WorldC", "WorldC_High"]
    if region is not None:
        return [f"World_{region}", f"World_{region}_High"]
    return [token]


def scene_window(r: Run, frames: list[dict[str, float]]) -> dict[str, Any]:
    # Recorder: 0 = scena startowa, każde zdarzenie Single dodaje 1.
    # Użyj całej tablicy loads, również wpisów bez domkniętego pomiaru czasu.
    names = [r.run.get("initialScene")] + [load.get("scene") for load in (r.run.get("loads") or [])]
    segments = []
    counts: dict[int, int] = {}
    times: dict[int, float] = {}
    for index, group in groupby(frames, key=lambda frame: int(frame["scene"])):
        samples = list(group)
        counts[index] = counts.get(index, 0) + len(samples)
        times[index] = times.get(index, 0.0) + math.fsum(f["frame_ms"] for f in samples)
        name = names[index] if index < len(names) else None
        segments.append({"index": index, "name": name, "frames": len(samples),
                         "first_t_s": samples[0]["t_s"], "last_t_s": samples[-1]["t_s"]})
    total_ms = math.fsum(times.values())
    shares = [
        {"index": i, "name": names[i] if i < len(names) else None, "frames": counts[i],
         "frame_share": counts[i] / len(frames), "frame_time_share": times[i] / total_ms}
        for i in sorted(counts)
    ]
    out = {"expected": r.expected_scene, "shares": shares, "segments": segments,
           "stream_route_events": r.stream_route_events, "status": "UNDECLARED", "reasons": []}
    if r.expected_scene is None:
        return out

    expected = expected_scene_names(r.expected_scene)
    target_names = {name.casefold() for name in expected}
    permitted = target_names | {name.casefold() for name in r.transition_scenes}
    target = [s for s in shares if s["name"] and s["name"].casefold() in target_names]
    frame_share = sum(s["frames"] for s in target) / len(frames) if frames else 0.0
    time_share = math.fsum(times[s["index"]] for s in target) / total_ms if total_ms else 0.0
    reasons = [
        f"nieoczekiwana scena {s['name']!r} (indeks {s['index']})"
        if s["name"] else f"brak nazwy sceny dla indeksu {s['index']}"
        for s in shares if not s["name"] or s["name"].casefold() not in permitted
    ]
    if frame_share < TARGET_SCENE_MIN_SHARE or time_share + 1e-12 < TARGET_SCENE_MIN_SHARE:
        reasons.append(f"cel {r.expected_scene!r}: udział {frame_share:.2%} klatek i {time_share:.2%} czasu klatek, "
                       f"minimum {TARGET_SCENE_MIN_SHARE:.0%} dla obu (WORKING_VALUE)")
    out.update(expected_names=expected, transition_scenes=list(r.transition_scenes),
               target_frame_share=frame_share, target_frame_time_share=time_share,
               min_target_share=TARGET_SCENE_MIN_SHARE, threshold_status="WORKING_VALUE",
               reasons=reasons, status="INVALID" if reasons else "PASS")
    return out


def _is_nonnegative_seconds(value: Any) -> bool:
    return type(value) in (int, float) and 0 <= value <= sys.float_info.max


def _completed_loads(loads: Any) -> list[dict[str, Any]]:
    if loads is None:
        return []
    if not isinstance(loads, list):
        raise FormatError("run.json: loads musi być tablicą")
    completed = []
    for index, load in enumerate(loads):
        location = f"run.json: loads[{index}]"
        if not isinstance(load, dict):
            raise FormatError(f"{location}: wpis musi być obiektem")
        location += f" (scena {load.get('scene')!r})"
        seconds = load.get("seconds")
        has_markers = "loadStart_s" in load and "firstFrameEnd_s" in load
        end = load.get("firstFrameEnd_s")
        if seconds == -1 and (not has_markers or end == -1):
            continue
        if not has_markers and seconds is None:
            continue
        if has_markers:
            start = load["loadStart_s"]
            if not (_is_nonnegative_seconds(start) and _is_nonnegative_seconds(end) and end >= start):
                raise FormatError(
                    f"{location}: niespójne znaczniki loadStart_s={start!r}, firstFrameEnd_s={end!r}, "
                    f"seconds={seconds!r}"
                )
            elapsed = float(end) - float(start)
            # Recorder zapisuje trzy double przez JsonUtility bez formatu F4. Dolicz
            # po jednej jednostce ostatniego miejsca każdego pola i odejmowania.
            if not _is_nonnegative_seconds(seconds) or abs(float(seconds) - elapsed) > (
                math.ulp(start) + math.ulp(end) + math.ulp(seconds) + math.ulp(elapsed)
            ):
                raise FormatError(
                    f"{location}: seconds={seconds!r} s, firstFrameEnd_s - loadStart_s={elapsed!r} s"
                )
        elif not _is_nonnegative_seconds(seconds):
            raise FormatError(f"{location}: seconds={seconds!r} musi być skończonym, nieujemnym czasem")
        completed.append(load)
    return completed


def analyze(r: Run, warmup_s: float | None = None) -> dict[str, Any]:
    """Liczby z runu (bez budżetu)."""
    loads = _completed_loads(r.run.get("loads"))
    opts = r.run.get("options") or {}
    warm = float(opts.get("warmupSeconds", 5.0)) if warmup_s is None else float(warmup_s)
    win = [f for f in r.frames if f["t_s"] >= warm]
    ms = [f["frame_ms"] for f in win]
    ft = summarize(ms)
    span = (win[-1]["t_s"] - win[0]["t_s"]) if len(win) > 1 else 0.0
    out: dict[str, Any] = {
        "warmup_s": warm,
        "frames_total": len(r.frames),
        "frames_window": len(win),
        "span_s": round(span, 3),
        "mean_fps": round(len(win) / span, 2) if span > 0 else None,
        "frame_ms": ft,
        "frames_over": {
            f"{t:g}": {"count": sum(1 for v in ms if v > t), "pct": (100.0 * sum(1 for v in ms if v > t) / len(ms)) if ms else None}
            for t in REPORT_THRESHOLDS_MS
        },
        "cpu_main_ms": summarize([f["cpu_main_ms"] for f in win if f["cpu_main_ms"] > 0]),
        "gpu_ms": summarize([f["gpu_ms"] for f in win if f["gpu_ms"] > 0]),
        "draw_calls": summarize([f["draw_calls"] for f in win if f["draw_calls"] >= 0]),
        "batches": summarize([f["batches"] for f in win if f["batches"] >= 0]),
        "setpass": summarize([f["setpass"] for f in win if f["setpass"] >= 0]),
        "tris": summarize([f["tris"] for f in win if f["tris"] >= 0]),
        "scenes_in_window": sorted({int(f["scene"]) for f in win}),
        "scene_window": scene_window(r, win),
    }
    out["render_counter_coverage"] = {
        key: {"samples": (out[key] or {}).get("samples", 0), "frames": len(win)}
        for key in ("draw_calls", "tris")
    }
    gcs = [f["gc_count"] for f in win]
    out["gc"] = {"collections_in_window": int(gcs[-1] - gcs[0]) if len(gcs) > 1 else (0 if gcs else None)}

    mem = r.memory
    out["unity_memory"] = {
        "allocated_mb_peak": _peak(mem, "allocated_mb"),
        "reserved_mb_peak": _peak(mem, "reserved_mb"),
        "mono_heap_mb_peak": _peak(mem, "mono_heap_mb"),
        "gfx_driver_mb_peak": _peak(mem, "gfx_driver_mb"),
        "reserved_mb_per_min": None,
    }
    trend = [(m["t_s"], m["reserved_mb"]) for m in mem if m["t_s"] is not None and m["reserved_mb"] is not None and m["t_s"] >= warm]
    if trend:
        s = slope_per_minute([t for t, _ in trend], [y for _, y in trend])
        out["unity_memory"]["reserved_mb_per_min"] = round(s, 2) if s is not None else None

    p = r.process
    out["process"] = {
        "samples": len(p),
        "declared_samples": r.declared_process_samples,
        "working_set_mb": {"peak": _peak(p, "working_set_mb")},
        "private_mb": {"peak": _peak(p, "private_mb")},
        "gpu_dedicated_mb": {"peak": _peak(p, "gpu_dedicated_mb")},
        "gpu_shared_mb": {"peak": _peak(p, "gpu_shared_mb")},
        "gpu_temp_c": {"peak": _peak(p, "gpu_temp_c")},
    }
    out["region_load_s"] = {
        "loads": [{"scene": l.get("scene"), "seconds": round(float(l["seconds"]), 3), "start": l.get("startSource")} for l in loads],
        "max": max((float(l["seconds"]) for l in loads), default=None),
    }
    return out


def metric_value(a: dict[str, Any], check: dict[str, Any]) -> float | None:
    """Wartość metryki z analizy dla wpisu budżetu."""
    m = check["metric"]
    if m == "frames_over_pct" or m == "frames_over_count":
        thr = float(check["threshold_ms"])
        ms = a.get("_ms_window")
        if ms is None:
            return None
        n = sum(1 for v in ms if v > thr)
        if m == "frames_over_count":
            return float(n)
        return 100.0 * n / len(ms) if ms else None
    cur: Any = a
    for part in m.split("."):
        if not isinstance(cur, dict) or part not in cur:
            raise KeyError(f"nieznana metryka budżetu: {m}")
        cur = cur[part]
        if cur is None:
            return None
    return float(cur) if isinstance(cur, (int, float)) else None


# Tolerancja progu czasu klatki równego okresowi limitu FPS (WORKING_VALUE). Przy `targetFrameRate` = 30 player trzyma
# klatkę ~33,33–33,34 ms (zegar systemowy), a budżet zapisuje okres zaokrąglony (33,3 / 16,7); bez tolerancji gra, która
# trzyma limit idealnie, dostaje FAIL p50. Tolerancja dotyczy tylko progów `frame_ms.*` leżących w ±1 % od okresu limitu.
CAP_TOLERANCE = 0.01


def effective_limit(check: dict[str, Any], lim: float, display: dict[str, Any] | None) -> float:
    """Limit sprawdzenia po uwzględnieniu limitu FPS (próg = okres limitu → okres × (1 + CAP_TOLERANCE))."""
    if not str(check.get("metric", "")).startswith("frame_ms."):
        return lim
    fps = (display or {}).get("targetFrameRate")
    try:
        fps = float(fps)
    except (TypeError, ValueError):
        return lim
    if fps <= 0:
        return lim
    period = 1000.0 / fps
    if abs(lim - period) > period * CAP_TOLERANCE:
        return lim
    return max(lim, round(period * (1.0 + CAP_TOLERANCE), 3))


def coverage_reasons(r: Run, warmup_s: float) -> list[str]:
    duration = (r.run.get("options") or {}).get("seconds")
    if type(duration) not in (int, float) or not math.isfinite(duration) or duration <= warmup_s:
        return ["run.json: options.seconds musi opisywać skończony czas pomiaru dłuższy od rozgrzewki"]
    if not r.frames:
        return ["frames.csv: brak próbek pokrywających okno pomiaru"]

    reasons = []
    end = r.frames[-1]["t_s"]
    if end + TIMESTAMP_RESOLUTION_S < duration:
        reasons.append(f"frames.csv: za krótki zapis, ostatnia próbka {end:.4f} s, koniec okna {duration:g} s")
    recording = r.run.get("recording")
    start = recording.get("windowStartRealtime_s") if isinstance(recording, dict) else None
    load_ends = [
        load["firstFrameEnd_s"] - start
        for load in r.run.get("loads") or []
        if isinstance(start, (int, float)) and isinstance(load.get("firstFrameEnd_s"), (int, float))
        and load["firstFrameEnd_s"] >= start
    ]

    previous = None
    for frame in r.frames:
        t = frame["t_s"]
        if t >= warmup_s:
            if previous is not None:
                # Recorder celowo opuszcza pierwszy Update po załadowaniu sceny.
                step = frame["frame"] - previous["frame"]
                if step == 2 and frame["scene"] != previous["scene"] and any(
                    abs(t - load_end) <= TIMESTAMP_RESOLUTION_S for load_end in load_ends
                ):
                    previous = frame
                    continue
                if step != 1:
                    reasons.append(f"frames.csv: nieciągłe numery klatek {previous['frame']:g} → {frame['frame']:g} przy {t:.4f} s")
                    break
            left = max(warmup_s, previous["t_s"]) if previous is not None else warmup_s
            gap = t - left - frame["frame_ms"] / 1000
            if gap > MAX_UNEXPLAINED_GAP_S:
                reasons.append(f"frames.csv: luka czasowa {gap:.4f} s bez próbki między {left:.4f} i {t:.4f} s "
                               f"(limit {MAX_UNEXPLAINED_GAP_S:g} s, WORKING_VALUE)")
                break
        previous = frame
    return reasons


def recording_issues(run: dict[str, Any]) -> tuple[list[str], list[str]]:
    """Zwróć powody nieważności oraz osobno braki w zapisie liczników."""
    recording = run.get("recording", {})
    if not isinstance(recording, dict):
        return ["run.json: recording musi być obiektem z polami focusLost i droppedFrames"], []
    invalid = []
    unconfirmed = []
    for key, event in (
        ("focusLost", "okno playera straciło fokus {count}× w trakcie pomiaru"),
        ("droppedFrames", "bufor klatek przepełniony ({count} klatek pominiętych) — zwiększ -metricsMaxFps"),
    ):
        field = f"run.json: recording.{key}"
        if key not in recording:
            unconfirmed.append(f"{field} niepotwierdzony (brak pola)")
            continue
        count = recording[key]
        if type(count) is not int or count < 0:
            invalid.append(f"{field} musi być nieujemną liczbą całkowitą JSON")
        elif count > 0:
            invalid.append(f"{field} — {event.format(count=count)}")
    return invalid, unconfirmed


def validity(r: Run, a: dict[str, Any], budget: dict[str, Any] | None) -> list[str]:
    """Powody, dla których pomiar jest nieważny (pusta lista = ważny)."""
    reasons = []
    if r.player_timed_out:
        reasons.append(f"timeout wrappera (limit czasu procesu playera; playerExitCode={r.player_exit_code})")
    elif r.player_exit_code not in (0, None):
        reason = f"proces playera zakończył się błędem (playerExitCode={r.player_exit_code})"
        if r.player_exit_code == 3:
            reason += " — timeout ładowania regionu"
        reasons.append(reason)
    observed = a["process"]["samples"]
    declared = a["process"]["declared_samples"]
    if declared is not None and observed != declared:
        reasons.append(f"process.csv zawiera {observed} wierszy danych, "
                       f"a {PROCESS_META_NAME} deklaruje processSamples={declared}")
    run = r.run
    duplicates = run.duplicate_fields if isinstance(run, _JsonObject) else ()
    for field, expected in (("isEditor", False), ("platform", "WindowsPlayer")):
        location = f"run.json: {field}"
        if field in duplicates:
            reasons.append(f"{location}: pole musi wystąpić dokładnie raz (powtórzenie)")
        elif field not in run:
            reasons.append(f"{location}: brak wymaganego pola")
        elif field == "isEditor" and run[field] is True:
            reasons.append(f"{location}: pomiar w edytorze (wymagany player Windows)")
        elif type(run[field]) is not type(expected) or run[field] != expected:
            reasons.append(f"{location}: wymagana wartość JSON {json.dumps(expected)}, "
                           f"otrzymano {json.dumps(run[field], ensure_ascii=False)}")
    min_frames = int((budget or {}).get("minFramesAfterWarmup", 600))
    if a["frames_window"] < min_frames:
        reasons.append(f"za mało klatek po rozgrzewce: {a['frames_window']} < {min_frames}")
    if run.get("endReason") not in ("duration",):
        reasons.append(f"run nie zakończył się po zadanym czasie (endReason={run.get('endReason')})")
    else:
        reasons.extend(coverage_reasons(r, a["warmup_s"]))
    reasons.extend(a["scene_window"]["reasons"])
    return reasons


def context_mismatch(run: dict[str, Any], cls: dict[str, Any]) -> list[str]:
    """Różnice warunków pomiaru względem definicji klasy (rozdzielczość, tier, limit FPS)."""
    out = []
    d = run.get("display") or {}
    res = cls.get("resolution")
    if res and [d.get("width"), d.get("height")] != list(res):
        out.append(f"rozdzielczość {d.get('width')}x{d.get('height')} != klasa {res[0]}x{res[1]}")
    tier = cls.get("tier")
    if tier and d.get("qualityName") != tier:
        out.append(f"tier {d.get('qualityName')} != klasa {tier}")
    fps = cls.get("targetFps")
    if fps and d.get("targetFrameRate") not in (fps,):
        out.append(f"limit FPS {d.get('targetFrameRate')} != klasa {fps}")
    return out


def cross_check(in_game: dict[str, Any] | None, ft: dict[str, Any] | None, tol_ms: float = 0.01) -> dict[str, Any] | None:
    """Zgodność percentyli policzonych w grze (run.json inGame, float32) z parserem (CSV z 3 miejscami po przecinku)."""
    if not in_game or not ft or int(in_game.get("samples", 0)) <= 0:
        return None
    diffs = {k: abs(float(in_game[f"{k}Ms"]) - float(ft[k])) for k in ("p50", "p95", "p99")}
    conflicts = []
    if in_game["samples"] != ft["samples"]:
        conflicts.append("samples")
    conflicts.extend(f"{k}Ms" for k, diff in diffs.items() if not diff <= tol_ms)
    return {"samples_game": int(in_game["samples"]), "samples_parser": ft["samples"],
            "max_diff_ms": round(max(diffs.values()), 4),
            "conflicts": conflicts, "ok": not conflicts}


def is_reference_machine(run: dict[str, Any], budget: dict[str, Any]) -> bool:
    """Stary mechanizm: dokładne gpu+cpu z `referenceMachines` w pliku budżetu (zachowany dla zgodności)."""
    sysj = run.get("system") or {}
    for m in budget.get("referenceMachines") or []:
        if m.get("gpu") == sysj.get("gpu") and m.get("cpu") == sysj.get("cpu"):
            return True
    return False


# klucz w `match` -> pole run.json system; *Contains = wszystkie podciągi muszą wystąpić, *Excludes = żaden (bez wielkości liter)
MATCH_KEYS = {
    "gpuContains": "gpu", "gpuExcludes": "gpu", "gpuVendorContains": "gpuVendor",
    "cpuContains": "cpu", "cpuExcludes": "cpu", "deviceModelContains": "deviceModel",
}
EMULATION_KEYS = ("resolution", "tier", "targetFps", "vSyncCount", "fullScreenModes")


def machine_matches(system: dict[str, Any] | None, match: dict[str, Any]) -> bool:
    sysj = system or {}
    for key, field in MATCH_KEYS.items():
        needles = match.get(key)
        if not needles:
            continue
        if isinstance(needles, str):
            needles = [needles]
        hay = str(sysj.get(field) or "").casefold()
        if key.endswith("Excludes"):
            if any(n.casefold() in hay for n in needles):
                return False
        elif not hay or not all(n.casefold() in hay for n in needles):
            return False
    return True


def _entry_has_class(entry: dict[str, Any], cls_name: str) -> bool:
    c = entry.get("classes")
    return cls_name in c if isinstance(c, (dict, list)) else False


def emulation_mismatch(run: dict[str, Any], cfg: dict[str, Any]) -> list[str]:
    """Różnice warunków runu względem metody emulacji klasy (D76). Brak pola w run.json = niezgodność (nie da się potwierdzić)."""
    d = run.get("display") or {}
    out = []
    res = cfg.get("resolution")
    if res and [d.get("width"), d.get("height")] != list(res):
        out.append(f"rozdzielczość {d.get('width')}x{d.get('height')} != emulacja {res[0]}x{res[1]}")
    if cfg.get("tier") and d.get("qualityName") != cfg["tier"]:
        out.append(f"tier {d.get('qualityName')} != emulacja {cfg['tier']}")
    if cfg.get("targetFps") and d.get("targetFrameRate") != cfg["targetFps"]:
        out.append(f"limit FPS {d.get('targetFrameRate')} != emulacja {cfg['targetFps']}")
    if "vSyncCount" in cfg and d.get("vSyncCount") != cfg["vSyncCount"]:
        out.append(f"VSync {d.get('vSyncCount')} != emulacja {cfg['vSyncCount']} (wymagane -VSync 0)")
    modes = cfg.get("fullScreenModes")
    if modes and d.get("fullScreenMode") not in modes:
        out.append(f"tryb ekranu {d.get('fullScreenMode')} nie jest jednym z {', '.join(modes)}")
    return out


def classify_measurement(run: dict[str, Any], budget: dict[str, Any] | None, machines: dict[str, Any] | None,
                         cls_name: str | None) -> dict[str, Any]:
    """Rodzaj pomiaru: reference (prawdziwy sprzęt klasy) / emulation (D76, zgodna konfiguracja) / informational."""
    out: dict[str, Any] = {"kind": "informational", "machine": None, "decision": None, "reasons": [], "annotation": None}
    if budget is None or not cls_name:
        out["reasons"].append("brak klasy budżetu (--class) — liczby bez porównania")
        return out
    system = run.get("system")
    if is_reference_machine(run, budget):
        out.update(kind="reference", machine="pc-budgets.json:referenceMachines")
        return out
    m = machines or {}
    for e in m.get("reference") or []:
        if _entry_has_class(e, cls_name) and machine_matches(system, e["match"]):
            out.update(kind="reference", machine=e["id"], decision=e.get("decision"))
            return out
    for e in m.get("emulation") or []:
        if not machine_matches(system, e["match"]):
            continue
        if not _entry_has_class(e, cls_name):
            out["reasons"].append(f"maszyna {e['id']} nie emuluje klasy {cls_name} (emuluje: {', '.join(e['classes'])})")
            continue
        mism = emulation_mismatch(run, e["classes"][cls_name])
        if mism:
            out["machine"] = e["id"]
            out["reasons"].extend(f"konfiguracja niezgodna z metodą emulacji: {x}" for x in mism)
            continue
        cfg = e["classes"][cls_name]
        dec = e.get("decision", "D76")
        real = cfg.get("realHardware") or f"klasy {cls_name}"
        out.update(kind="emulation", machine=e["id"], decision=dec,
                   annotation=f"EMULACJA ({dec}) — nie zastępuje pomiaru na sprzęcie klasy {cls_name} ({real}) "
                              f"przed obietnicą wymagań sprzętowych")
        return out
    if not out["reasons"]:
        sysj = system or {}
        out["reasons"].append(f"maszyna (GPU {sysj.get('gpu')!r}, CPU {sysj.get('cpu')!r}) nie jest w pc-machines.json "
                              f"jako referencyjna ani emulująca klasę {cls_name}")
    return out


def evaluate(r: Run, budget: dict[str, Any] | None, cls_name: str | None, warmup_s: float | None = None,
             allow_mismatch: bool = False, machines: dict[str, Any] | None = None, *,
             budget_path: Path | None = None) -> dict[str, Any]:
    if warmup_s is None and budget is not None and "warmupSeconds" not in (r.run.get("options") or {}):
        warmup_s = float(budget.get("warmupSeconds", 5.0))
    a = analyze(r, warmup_s)
    a["_ms_window"] = [f["frame_ms"] for f in r.frames if f["t_s"] >= a["warmup_s"]]
    invalid_recording, unconfirmed_recording = recording_issues(r.run)
    # --warmup zmienia okno budżetu, ale gra podsumowała okno z run.json.
    in_game = r.run.get("inGame")
    producer_ft = a["frame_ms"]
    producer_warmup = (r.run.get("options") or {}).get("warmupSeconds", a["warmup_s"])
    if in_game and producer_warmup != a["warmup_s"]:
        producer_ft = summarize([f["frame_ms"] for f in r.frames if f["t_s"] >= float(producer_warmup)])
    cc = cross_check(in_game, producer_ft)
    if cc:
        cc["warmup_s"] = producer_warmup
        for field in cc["conflicts"]:
            key = field.removesuffix("Ms")
            invalid_recording.append(
                f"run.json inGame.{field}={in_game[field]} nie zgadza się z frames.csv ({producer_ft[key]})"
            )
    report: dict[str, Any] = {
        "format": "kamion/pc-report/1",
        "run": {k: r.run.get(k) for k in ("label", "buildLabel", "development", "isEditor", "unityVersion", "endReason", "platform")},
        "system": r.run.get("system"),
        "display": r.run.get("display"),
        "options": r.run.get("options"),
        "in_game": in_game,
        "player_process": {"exit_code": r.player_exit_code,
                           "timed_out": r.player_timed_out if r.player_exit_code is not None else None},
        "metrics": {k: v for k, v in a.items() if not k.startswith("_")},
        "invalid_reasons": validity(r, a, budget) + invalid_recording,
        "recording_warnings": unconfirmed_recording,
        "cross_check": cc,
    }
    verdict = "NO_BUDGET"
    checks = []
    class_mismatches = []
    if budget is not None and cls_name:
        report["invalid_reasons"].extend(unconfirmed_recording)
        report["recording_warnings"] = []
        classes = budget.get("classes") or {}
        if cls_name not in classes:
            raise KeyError(f"brak klasy {cls_name!r} w budżecie (są: {', '.join(classes)})")
        cls = classes[cls_name]
        class_mismatches = context_mismatch(r.run, cls)
        report["class"] = {"name": cls_name, "label": cls.get("label"), "status": cls.get("status", budget.get("status")),
                           "context_mismatch": class_mismatches}
        report["reference_machine"] = is_reference_machine(r.run, budget)
        for c in cls.get("checks", []):
            metric = c["metric"]
            number_fields = ("max",)
            if metric in ("frames_over_count", "frames_over_pct"):
                number_fields = ("threshold_ms", "max")
            for field in number_fields:
                number = c.get(field)
                if type(number) not in (int, float) or not -sys.float_info.max <= number <= sys.float_info.max:
                    source = f"{budget_path}: " if budget_path is not None else ""
                    raise FormatError(
                        f"{source}klasa {cls_name!r}, metryka {metric}: "
                        f"{field} musi być skończoną liczbą JSON"
                    )
            v = metric_value(a, c)
            counter, _, statistic = metric.partition(".")
            coverage = a["render_counter_coverage"].get(counter) if statistic == "p95" else None
            reason = None
            if coverage is not None and coverage["samples"] < coverage["frames"]:
                v = None
                reason = "brak pełnych danych"
            lim = float(c["max"])
            eff = effective_limit(c, lim, r.run.get("display"))
            st = "NO_DATA" if v is None else ("PASS" if v <= eff else "FAIL")
            name = metric + (f">{c['threshold_ms']:g}ms" if "threshold_ms" in c else "")
            checks.append({"metric": name, "value": v, "max": lim, "status": st,
                           **({"reason": reason} if reason else {}),
                           **({"max_effective": eff} if eff != lim else {}),
                           "value_status": c.get("status", cls.get("status", budget.get("status", "WORKING_VALUE")))})
        if report["invalid_reasons"] or (class_mismatches and not allow_mismatch):
            verdict = "INVALID"
        elif any(c["status"] == "FAIL" for c in checks):
            verdict = "FAIL"
        elif any(c["status"] == "NO_DATA" for c in checks):
            verdict = "INCOMPLETE"
        else:
            verdict = "PASS"
    elif report["invalid_reasons"]:
        verdict = "INVALID"
    report["checks"] = checks
    report["verdict"] = verdict
    meas = classify_measurement(r.run, budget, machines, cls_name)
    if allow_mismatch and class_mismatches:
        meas.update(kind="informational", annotation=None)
        meas["reasons"].extend(f"konfiguracja niezgodna z klasą budżetu: {issue}" for issue in class_mismatches)
    if r.player_exit_code is None:
        meas["reasons"].append(f"brak {PROCESS_META_NAME} — kod zakończenia procesu playera niepotwierdzony")
    if verdict != "PASS" and meas["kind"] != "informational":
        meas["reasons"].append(f"werdykt {verdict} (bramkę zalicza tylko PASS)")
    report["measurement_kind"] = meas["kind"]
    report["measurement"] = meas
    report["gate_eligible"] = verdict == "PASS" and r.player_exit_code == 0 and meas["kind"] in ("reference", "emulation")
    return report


def exit_code(report: dict[str, Any]) -> int:
    v = report["verdict"]
    if v == "INVALID":
        return EXIT_INVALID
    if v == "FAIL":
        return EXIT_FAIL
    return EXIT_OK


# ---------------------------------------------------------------- raport MD


def _f(v: Any, nd: int = 2) -> str:
    if v is None:
        return "—"
    if isinstance(v, float):
        return f"{v:.{nd}f}".replace(".", ",")
    return str(v)


def render_md(rep: dict[str, Any]) -> str:
    m = rep["metrics"]
    if m is None:
        return (
            "# Raport pomiaru PC (ADR 0266)\n\n"
            f"**Werdykt budżetu: {rep['verdict']}**\n\n"
            "Zalicza bramkę: **NIE**.\n\n"
            + "".join(f"- POMIAR NIEWAŻNY: {reason}\n" for reason in rep["invalid_reasons"])
        )
    s = rep.get("system") or {}
    d = rep.get("display") or {}
    L = []
    L.append("# Raport pomiaru PC (ADR 0266)")
    L.append("")
    L.append(f"**Werdykt budżetu: {rep['verdict']}**" + (f" — klasa `{rep['class']['name']}` ({rep['class']['status']})" if rep.get("class") else ""))
    meas = rep.get("measurement") or {}
    kind = rep.get("measurement_kind", "informational")
    if meas.get("annotation"):
        L.append(f"**{meas['annotation']}.**")
        L.append("")
    if rep.get("class"):
        ref = "TAK" if rep.get("reference_machine") else "NIE"
        kind_txt = {"reference": "pomiar referencyjny (prawdziwy sprzęt klasy)",
                    "emulation": f"emulacja klasy na maszynie `{meas.get('machine')}` ({meas.get('decision')})",
                    "informational": "wynik informacyjny, nie zalicza bramki"}[kind]
        gate = "TAK" if rep.get("gate_eligible") else "NIE"
        L.append(f"Rodzaj pomiaru: **{kind}** — {kind_txt}. Zalicza bramkę: **{gate}**. Maszyna referencyjna: {ref}. "
                 f"Wszystkie progi to `WORKING_VALUE` do decyzji właściciela.")
        for reason in meas.get("reasons") or []:
            L.append(f"- Dlaczego nie zalicza: {reason}")
    for reason in rep["invalid_reasons"]:
        L.append(f"- POMIAR NIEWAŻNY: {reason}")
    for warning in rep.get("recording_warnings", []):
        L.append(f"- {warning}")
    player_exit = (rep.get("player_process") or {}).get("exit_code")
    L.append(f"Kod zakończenia procesu playera: {_f(player_exit) if player_exit is not None else 'niepotwierdzony'}.")
    for mm in (rep.get("class") or {}).get("context_mismatch", []):
        L.append(f"- Niezgodne warunki z klasą: {mm}")
    L.append("")
    L.append("## Maszyna i ustawienia")
    L.append(f"- CPU: {s.get('cpu')} ({s.get('cpuCores')} wątków logicznych), RAM {s.get('systemMemoryMb')} MB")
    L.append(f"- GPU: {s.get('gpu')} ({s.get('gpuMemoryMb')} MB), API {s.get('graphicsApi')}; OS {s.get('os')}")
    L.append(f"- Ekran: {d.get('width')}x{d.get('height')} {d.get('fullScreenMode')}, {_f(d.get('refreshRateHz'), 1)} Hz, "
             f"VSync {d.get('vSyncCount')}, limit FPS {d.get('targetFrameRate')}, tier {d.get('qualityName')}")
    run = rep.get("run") or {}
    L.append(f"- Build: {run.get('buildLabel')} (development={run.get('development')}, Unity {run.get('unityVersion')}), etykieta `{run.get('label')}`")
    L.append("")
    L.append("## Klatki")
    ft = m.get("frame_ms") or {}
    L.append(f"Okno: {m['frames_window']} klatek po rozgrzewce {_f(m['warmup_s'], 1)} s, {_f(m['span_s'], 1)} s, średnio {_f(m['mean_fps'], 1)} FPS.")
    duration = (rep.get("options") or {}).get("seconds")
    if type(duration) in (int, float) and math.isfinite(duration) and duration > m["warmup_s"]:
        L.append(f"Deklarowane okno po rozgrzewce: {_f(duration - m['warmup_s'], 1)} s.")
    L.append("")
    L.append("| | p50 | p95 | p99 | max |")
    L.append("|---|---|---|---|---|")
    for key, label in (("frame_ms", "czas klatki [ms]"), ("cpu_main_ms", "CPU główny wątek [ms]"), ("gpu_ms", "GPU [ms]"),
                       ("draw_calls", "draw calls"), ("batches", "batches"), ("tris", "trójkąty")):
        v = m.get(key)
        if v:
            nd = 2 if key.endswith("_ms") else 0
            L.append(f"| {label} | {_f(v['p50'], nd)} | {_f(v['p95'], nd)} | {_f(v['p99'], nd)} | {_f(v['max'], nd)} |")
        else:
            L.append(f"| {label} | — | — | — | — |")
    L.append("")
    for key, label in (("draw_calls", "Draw calls"), ("tris", "Trójkąty")):
        coverage = m["render_counter_coverage"][key]
        L.append(f"- {label} — odczyty/klatki po rozgrzewce: {coverage['samples']}/{coverage['frames']}.")
    L.append("")
    L.append("Klatki ponad próg: " + ", ".join(f"> {k} ms: {v['count']} ({_f(v['pct'], 2)} %)" for k, v in m["frames_over"].items()))
    L.append("")
    scenes = m["scene_window"]
    L.append("## Sceny w oknie po rozgrzewce")
    if scenes["expected"] is None:
        L.append("Cel sceny: brak deklaracji.")
    else:
        L.append(f"Cel `{scenes['expected']}`: **{scenes['status']}**, "
                 f"{scenes['target_frame_share']:.2%} klatek i {scenes['target_frame_time_share']:.2%} czasu klatek. "
                 f"Minimum {scenes['min_target_share']:.0%} dla obu (`WORKING_VALUE`).")
        if scenes["transition_scenes"]:
            L.append("Zadeklarowane sceny przejściowe: " + ", ".join(scenes["transition_scenes"]))
    L.append("")
    L.append("| Indeks | Scena | Klatki | Udział klatek | Udział czasu klatek |")
    L.append("|---:|---|---:|---:|---:|")
    for row in scenes["shares"]:
        L.append(f"| {row['index']} | {row['name'] or 'nieznana'} | {row['frames']} | "
                 f"{row['frame_share']:.2%} | {row['frame_time_share']:.2%} |")
    L.append("")
    L.append("Kolejność odcinków: " + (" → ".join(
        f"{s['name'] or 'nieznana'} [{s['index']}] ({s['first_t_s']:g}–{s['last_t_s']:g} s)"
        for s in scenes["segments"]
    ) or "—"))
    if scenes["stream_route_events"]:
        L.append("")
        L.append("Kontynuacje tras odnotowane w Player.log w całym przebiegu:")
        L.extend(f"- `{event}`" for event in scenes["stream_route_events"])
    L.append("")
    L.append("## Pamięć i ładowanie")
    um, pr = m["unity_memory"], m["process"]
    if pr.get("declared_samples") is not None:
        L.append(f"- Próbki procesu w `process.csv` względem deklaracji wrappera — "
                 f"{pr['samples']}/{pr['declared_samples']}.")
    L.append(f"- Unity: allocated szczyt {_f(um['allocated_mb_peak'], 0)} MB, reserved szczyt {_f(um['reserved_mb_peak'], 0)} MB, "
             f"trend reserved {_f(um['reserved_mb_per_min'], 2)} MB/min, sterownik grafiki {_f(um['gfx_driver_mb_peak'], 0)} MB (tylko development)")
    L.append(f"- Proces (liczniki Windows): prywatna szczyt {_f(pr['private_mb']['peak'], 0)} MB, working set {_f(pr['working_set_mb']['peak'], 0)} MB, "
             f"VRAM dedykowany {_f(pr['gpu_dedicated_mb']['peak'], 0)} MB, temp. GPU {_f(pr['gpu_temp_c']['peak'], 0)} °C")
    L.append(f"- GC w oknie: {m['gc']['collections_in_window']}")
    loads = m["region_load_s"]["loads"]
    L.append("- Ładowanie scen: " + (", ".join(f"{l['scene']} {_f(l['seconds'], 2)} s ({l['start']})" for l in loads) if loads else "—"))
    ig = rep.get("in_game")
    cc = rep.get("cross_check")
    if ig and cc:
        L.append(f"- Kontrola krzyżowa (rozgrzewka {cc['warmup_s']} s, próbki gra/CSV {cc['samples_game']}/{cc['samples_parser']}): "
                 f"p50 {_f(ig.get('p50Ms'))} / p95 {_f(ig.get('p95Ms'))} / p99 {_f(ig.get('p99Ms'))} ms"
                 f" — {'zgodne' if cc['ok'] else 'NIEZGODNE'} z parserem (maks. różnica {_f(cc['max_diff_ms'], 3)} ms)")
    if rep["checks"]:
        L.append("")
        L.append("## Budżet")
        L.append("| metryka | wartość | limit | wynik | status liczby |")
        L.append("|---|---|---|---|---|")
        for c in rep["checks"]:
            lim = _f(c['max']) + (f" (z tolerancją limitu FPS {_f(c['max_effective'], 3)})" if "max_effective" in c else "")
            status = c["status"] + (f" ({c['reason']})" if "reason" in c else "")
            L.append(f"| {c['metric']} | {_f(c['value'])} | {lim} | {status} | {c['value_status']} |")
    L.append("")
    return "\n".join(L)


# ---------------------------------------------------------------- CLI


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="Raport pomiaru PC (ADR 0266)")
    ap.add_argument("run_dir", type=Path)
    ap.add_argument("--budget", type=Path, default=DEFAULT_BUDGET)
    ap.add_argument("--machines", type=Path, default=DEFAULT_MACHINES,
                    help="maszyny referencyjne / emulujące klasy (D76), format kamion/pc-machines/1")
    ap.add_argument("--class", dest="cls", default=None, help="min | zalecany | wysoki (brak = bez porównania)")
    ap.add_argument("--warmup", type=float, default=None, help="nadpisuje rozgrzewkę z run.json [s]")
    ap.add_argument("--expect-scene", help="cel sceny dla pomiaru bez -scene w pc-metrics-meta.json")
    ap.add_argument("--transition-scene", action="append", help="dopuszczalna scena przejściowa (nazwa Unity, można powtórzyć)")
    ap.add_argument("--allow-context-mismatch", action="store_true",
                    help="porównuj mimo innej rozdzielczości/tieru/limitu FPS niż klasa (wynik tylko informacyjny)")
    ap.add_argument("--out", type=Path, default=None, help="prefiks plików raportu (domyślnie <run_dir>/pc-report)")
    args = ap.parse_args(argv)
    try:
        inputs = report_input_hashes(args.run_dir)
        r = load_run(args.run_dir, args.expect_scene, args.transition_scene)
        budget = load_budget(args.budget) if args.cls else None
        machines = None
        if args.cls and (args.machines != DEFAULT_MACHINES or DEFAULT_MACHINES.exists()):
            machines = load_machines(args.machines)
        rep = evaluate(r, budget, args.cls, args.warmup, args.allow_context_mismatch, machines, budget_path=args.budget)
        if inputs != report_input_hashes(args.run_dir):
            raise FormatError("pliki pomiaru zmieniły się podczas przygotowania raportu")
        rep["inputs_sha256"] = inputs
    except (AmbiguousPlayerMetadata, AmbiguousWarmup, InvalidCsvWidth) as e:
        print(f"pc_metrics: {e}", file=sys.stderr)
        rep = {
            "verdict": "INVALID",
            "gate_eligible": False,
            "measurement_kind": "informational",
            "invalid_reasons": [str(e)],
            "metrics": None,
            "inputs_sha256": inputs,
        }
    except (OSError, FormatError, KeyError, ValueError) as e:
        print(f"pc_metrics: {e}", file=sys.stderr)
        return EXIT_INVALID
    prefix = args.out or (args.run_dir / "pc-report")
    prefix.parent.mkdir(parents=True, exist_ok=True)
    Path(str(prefix) + ".json").write_text(json.dumps(rep, ensure_ascii=False, indent=2), encoding="utf-8")
    Path(str(prefix) + ".md").write_text(render_md(rep), encoding="utf-8")
    if rep["metrics"] is not None:
        ft = rep["metrics"].get("frame_ms") or {}
        print(f"verdict={rep['verdict']} frames={rep['metrics']['frames_window']} p50={ft.get('p50')} p95={ft.get('p95')} "
              f"p99={ft.get('p99')} -> {prefix}.md kind={rep['measurement_kind']} gate_eligible={str(rep['gate_eligible']).lower()}")
    return exit_code(rep)


if __name__ == "__main__":
    sys.exit(main())
