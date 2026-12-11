"""Zestawienie A/B z */pc-report.json, pc-metrics-meta.json i d3d-ab.log."""

import argparse
import hashlib
import json
import math
import re
from pathlib import Path


DEFAULT_ROOT = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-s23\d3d-ab")
REQUIRED_APIS = ("Direct3D11", "Direct3D12")
KNOWN_VERDICTS = ("PASS", "FAIL", "INCOMPLETE", "NO_BUDGET", "INVALID")
FRAME_FIELDS = ("p50", "p95", "p99", "max")
DISPLAY_FIELDS = ("width", "height", "qualityName", "vSyncCount", "fullScreenMode", "refreshRateHz")
WINDOW_FIELDS = ("options.seconds", "metrics.warmup_s")
DRIVE_FLAGS = ("-stream", "-autopilot", "-speed", "-trailer")
# Aliasy konfiguracji z DrivingLabBootstrap.ParseSpawn.
TRAILER_ALIASES = {"pusta": "empty", "24": "24t", "40": "40t"}
KNOWN_FULLSCREEN_MODES = ("ExclusiveFullScreen", "FullScreenWindow", "MaximizedWindow", "Windowed")
HASH_FIELDS = (
    # ADR 0276: pierwsze 12 znaków SHA-256 manifestu Kamion_Data.
    ("contentHash", "danych", r"[0-9a-f]{12}", "12 małych znaków szesnastkowych"),
    ("exeSha256", "EXE", r"[0-9a-fA-F]{64}", "64 znaki szesnastkowe SHA-256"),
)


class JsonObject(dict):
    def __init__(self, pairs):
        super().__init__()
        self.duplicate_keys = set()
        for key, value in pairs:
            if key in self:
                self.duplicate_keys.add(key)
            self[key] = value


def read_plan_report(payload):
    report = json.loads(payload, object_pairs_hook=JsonObject)
    for path in (
        *(("metrics", "frame_ms", field) for field in FRAME_FIELDS),
        ("metrics", "frames_window"),
        *(("metrics", "frames_over", "100", field) for field in ("count", "pct")),
        ("verdict",),
        ("system", "graphicsApi"),
        ("run", "buildLabel"),
        ("display", "targetFrameRate"),
        *(("display", field) for field in DISPLAY_FIELDS),
    ):
        parent = report
        for index, field in enumerate(path, start=1):
            if not isinstance(parent, JsonObject):
                break
            if field in parent.duplicate_keys:
                raise ValueError(f"powielone pole {'.'.join(path[:index])!r}")
            parent = parent.get(field)
    return report


def report_identity(report):
    inputs = report.get("inputs_sha256")
    if "inputs_sha256" not in report.duplicate_keys and isinstance(inputs, JsonObject):
        source_files = ("run.json", "frames.csv")
        digests = tuple(inputs.get(name) for name in source_files)
        if inputs.duplicate_keys.isdisjoint(source_files) and all(
            isinstance(digest, str) and re.fullmatch(r"[0-9a-fA-F]{64}", digest)
            for digest in digests
        ):
            return ("trace", *(digest.lower() for digest in digests))

    # B-547: archiwalne raporty porównujemy po treści niezależnie od formatowania.
    body = json.dumps(report, sort_keys=True, separators=(",", ":"))
    return ("report", hashlib.sha256(body.encode("ascii")).hexdigest())


def is_finite_number(value):
    return type(value) is int or (type(value) is float and math.isfinite(value))


def is_positive_finite_number(value):
    return is_finite_number(value) and value > 0


def frame_statistics_error(frame):
    previous_field = None
    previous_value = None
    for field in FRAME_FIELDS:
        if field != "p99" and field not in frame:
            continue
        value = frame.get(field)
        if not is_positive_finite_number(value):
            shown = json.dumps(value) if field in frame else "(brak pola)"
            return f"metrics.frame_ms.{field} = {shown}. Wymagana dodatnia, skończona liczba."
        if previous_field is not None and previous_value > value:
            return (f"metrics.frame_ms.{previous_field} = {previous_value} > "
                    f"metrics.frame_ms.{field} = {value}. Wymagana kolejność niemalejąca.")
        previous_field, previous_value = field, value
    return None


def format_cell(value):
    if value is None:
        return "-"
    if isinstance(value, float):
        return f"{value:.2f}"
    return str(value)


def report_object(parent, field, *, optional=False):
    value = parent.get(field)
    if value is None and optional:
        return {}
    if not isinstance(value, dict):
        raise ValueError(f"pole {field!r} musi być obiektem JSON")
    return value


def read_frames_over_100(metrics, frame):
    if "frames_over" not in metrics:
        return "UNVERIFIED"
    over = metrics["frames_over"]
    if not isinstance(over, dict):
        raise ValueError("pole 'metrics.frames_over' musi być obiektem JSON")
    if "100" not in over:
        return "UNVERIFIED"
    entry = over["100"]
    field = "metrics.frames_over.100"
    if not isinstance(entry, dict):
        raise ValueError(f"pole {field!r} musi być obiektem JSON")

    if "count" not in entry:
        raise ValueError(f"brak pola {field + '.count'!r}")
    count = entry["count"]
    if type(count) is not int:
        raise ValueError(f"{field}.count = {json.dumps(count)}. Wymagana liczba całkowita")

    frames = metrics.get("frames_window")
    if type(frames) is not int or frames <= 0:
        return count  # Diagnostykę nieprawidłowego okna wypisuje kontrola pokrycia.
    if not 0 <= count <= frames:
        raise ValueError(f"{field}.count = {count}. Wymagany zakres 0…{frames} (metrics.frames_window)")

    maximum = frame.get("max")
    if is_positive_finite_number(maximum) and (count > 0) != (maximum > 100):
        raise ValueError(f"{field}.count = {count} jest sprzeczny z metrics.frame_ms.max = {maximum} "
                         "(liczone są wyłącznie klatki >100 ms)")

    if "pct" in entry:
        pct = entry["pct"]
        expected = (count / frames) * 100
        # Tolerancja na różnice zaokrąglenia w arytmetyce float między parserami.
        if not (is_finite_number(pct) and 0 <= pct <= 100
                and math.isclose(pct, expected, rel_tol=1e-12)):
            raise ValueError(f"{field}.pct = {json.dumps(pct)}. Oczekiwano {expected:g}% "
                             f"dla {field}.count = {count} i metrics.frames_window = {frames}")

    frames_at_or_below_100 = frames - count
    for percentile in (50, 95, 99):
        name = f"p{percentile}"
        value = frame.get(name)
        if not is_positive_finite_number(value):
            continue  # Dziedzinę percentyli sprawdza kontrola pokrycia.
        rank = (percentile * frames + 99) // 100
        if (value > 100) != (rank > frames_at_or_below_100):
            raise ValueError(f"{field}.count = {count} z {frames} klatek jest sprzeczny z "
                             f"metrics.frame_ms.{name} = {value} ms "
                             f"(ranga {rank}, klatki do 100 ms włącznie: {frames_at_or_below_100})")
    return count


def read_measurement(report, *, plan=False):
    if not isinstance(report, dict):
        raise ValueError("raport musi zawierać obiekt JSON")
    verdict = report.get("verdict")
    if not isinstance(verdict, str) or not verdict.strip():
        raise ValueError("pole 'verdict' jest wymagane jako niepusty tekst")
    if verdict not in KNOWN_VERDICTS:
        raise ValueError(f"pole 'verdict' ma nieznaną wartość {verdict!r}")
    api = report_object(report, "system", optional=True).get("graphicsApi")
    run = report.get("run")
    build_label = run.get("buildLabel") if isinstance(run, dict) else None
    build_label = (build_label.strip() or None) if isinstance(build_label, str) else None
    display = report.get("display")
    target_fps = display.get("targetFrameRate") if isinstance(display, dict) else None
    if type(target_fps) is not int or (target_fps != -1 and target_fps <= 0):
        target_fps = None
    metrics = report_object(report, "metrics")
    frame = report_object(metrics, "frame_ms", optional=True)
    if plan:
        over_100 = read_frames_over_100(metrics, frame)
    else:
        over = report_object(metrics, "frames_over", optional=True)
        over_100 = report_object(over, "100", optional=True).get("count")
    process = report_object(metrics, "process", optional=True)
    return (
        api, verdict, build_label, target_fps, metrics.get("frames_window"),
        *(frame.get(field) for field in FRAME_FIELDS),
        over_100,
        report_object(process, "private_mb", optional=True).get("peak"),
        report_object(process, "gpu_dedicated_mb", optional=True).get("peak"),
        report_object(metrics, "cpu_main_ms", optional=True).get("p50"),
        report_object(metrics, "gpu_ms", optional=True).get("p50"),
    )


def read_metadata(path):
    try:
        meta = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=JsonObject)
    except FileNotFoundError:
        return JsonObject(())
    if not isinstance(meta, JsonObject):
        raise ValueError("metadane muszą zawierać obiekt JSON")
    return meta


def read_declared_arguments(meta, *, required=True):
    if "arguments" in meta.duplicate_keys:
        raise ValueError("powielone pole 'arguments'")
    if "arguments" not in meta:
        if required:
            raise ValueError("brak pola 'arguments' z flagą -scene")
        return []
    arguments = meta["arguments"]
    if not isinstance(arguments, list):
        raise ValueError("pole 'arguments' musi być tablicą")
    return arguments


def read_flag(arguments, flag, *, required=False, read_value=True):
    # Wrapper zapisuje null po bezwartościowych flagach Extra (np. -force-d3d12).
    flags = [index for index, arg in enumerate(arguments)
             if isinstance(arg, str) and arg.casefold() == flag]
    if not flags:
        if required:
            raise ValueError(f"brak flagi {flag} w 'arguments'")
        return None
    if len(flags) > 1:
        raise ValueError(f"powtórzona flaga {flag} w 'arguments'")
    if not read_value:
        return None
    value_index = flags[0] + 1
    value = arguments[value_index] if value_index < len(arguments) else None
    if value is None or (isinstance(value, str) and (value.startswith("-") or not value.strip())):
        raise ValueError(f"brak wartości po fladze {flag} w 'arguments'")
    if not isinstance(value, str):
        raise ValueError(f"wartość po fladze {flag} w 'arguments' musi być tekstem")
    return value


def read_drive_settings(arguments):
    stream = read_flag(arguments, "-stream")
    autopilot = read_flag(arguments, "-autopilot")
    speed = read_flag(arguments, "-speed", read_value=autopilot is not None)
    if speed is not None:
        if not re.fullmatch(r"[+]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?", speed.strip()):
            raise ValueError("wartość po fladze -speed musi być dodatnią liczbą w km/h")
        speed = float(speed)
        if speed <= 0 or not math.isfinite(speed):
            raise ValueError("wartość po fladze -speed musi być dodatnią, skończoną liczbą w km/h")
    settings = {"-stream": stream, "-autopilot": autopilot}
    if autopilot is not None:
        settings["-speed"] = speed
    return settings


def read_trailer_declaration(arguments):
    value = read_flag(arguments, "-trailer")
    if value is None:
        return None
    value = value.strip().lower()
    return TRAILER_ALIASES.get(value, value)


def report_drive_agreement(mode_drives):
    statuses = set()
    for fps, runs in sorted(mode_drives.items()):
        for flag in DRIVE_FLAGS:
            applicable = [(run, api, settings[flag]) for run, api, settings in runs if flag in settings]
            if not applicable:
                continue
            values = {value for _, _, value in applicable}
            prefix = f"Zgodność warunków jazdy A/B dla {fps} FPS, {flag}"
            if len(values) > 1:
                statuses.add("NIEZGODNE")
                print(f"{prefix}: NIEZGODNE.")
                for run, api, value in applicable:
                    detail = "(brak flagi)" if value is None else json.dumps(value, ensure_ascii=False)
                    print(f"- {run} ({api}): {flag} = {detail}")
            elif len({api for _, api, _ in applicable}) == len(REQUIRED_APIS):
                value = applicable[0][2]
                if value is None:
                    statuses.add("UNVERIFIED")
                    print(f"{prefix}: UNVERIFIED. Brak deklaracji.")
                else:
                    print(f"{prefix}: ZGODNE. {json.dumps(value, ensure_ascii=False)}.")
    return statuses


def report_scene_agreement(mode_scenes, scene_errors):
    mismatch = False
    for fps, runs in sorted(mode_scenes.items()):
        prefix = f"Zgodność deklaracji sceny A/B dla {fps} FPS"
        if len({scene.casefold() for _, _, scene in runs}) > 1:
            mismatch = True
            print(f"{prefix}: NIEZGODNE.")
            for run, api, scene in runs:
                print(f"- {run} ({api}): -scene {json.dumps(scene, ensure_ascii=False)}")
        elif fps not in scene_errors and len({api for _, api, _ in runs}) == len(REQUIRED_APIS):
            print(f"{prefix}: ZGODNE. {json.dumps(runs[0][2], ensure_ascii=False)}.")
    return mismatch


def report_hash_agreement(field, label, groups, report_count, complete):
    prefix = f"Zgodność {label} A/B"
    if len(groups) > 1:
        print(f"{prefix}: NIEZGODNE. Ważne pomiary mają różne skróty {field}.")
        for digest, runs in sorted(groups.items()):
            print(f"- {digest}: {', '.join(runs)}")
        return "NIEZGODNE"
    unknown = report_count - sum(len(runs) for runs in groups.values())
    if unknown:
        print(f"{prefix}: UNVERIFIED. Ważne pomiary bez poprawnego skrótu: {unknown}.")
        return "UNVERIFIED"
    if complete:
        print(f"{prefix}: ZGODNE. {field}: {next(iter(groups))}.")
        return "ZGODNE"


def report_hardware_agreement(runs, complete):
    statuses = set()
    for field in ("cpu", "gpu"):
        key = f"system.{field}"
        prefix = f"Zgodność sprzętu A/B, {key}"
        groups = {}
        unknown = []
        invalid = False
        for path, api, system in runs:
            run = path.parent.name
            if field in system.duplicate_keys:
                print(f"BŁĄD: {path} ({run}): powielone pole {key!r}.")
                invalid = True
            elif field not in system:
                unknown.append(run)
            elif not isinstance(system[field], str):
                print(f"BŁĄD: {path} ({run}): pole {key!r} musi być tekstem.")
                invalid = True
            elif value := system[field].strip():
                groups.setdefault(value, []).append(f"{run} ({api})")
            else:
                unknown.append(run)
        if invalid:
            statuses.add("BŁĄD")
        if len(groups) > 1:
            statuses.add("NIEZGODNE")
            print(f"{prefix}: NIEZGODNE.")
            for value, names in sorted(groups.items()):
                print(f"- {json.dumps(value, ensure_ascii=False)}: {', '.join(names)}")
        elif complete and not unknown and not invalid:
            print(f"{prefix}: ZGODNE. {json.dumps(next(iter(groups)), ensure_ascii=False)}.")
        if unknown:
            statuses.add("UNVERIFIED")
            print(f"{prefix}: UNVERIFIED. Brak wartości: {', '.join(unknown)}.")
    return statuses


def format_coverage(counts, expected=None):
    suffix = f"/{expected}" if expected is not None else ""
    return ", ".join(f"{api}={counts.get(api, 0)}{suffix}" for api in REQUIRED_APIS)


def report_mode_coverage(mode_counts, plan):
    unknown = mode_counts.get(None)
    incomplete = False
    for fps in sorted((mode_counts.keys() | plan.keys()) - {None}):
        counts = mode_counts.get(fps, {})
        expected = plan.get(fps)
        minimum = expected if expected is not None else 1
        missing = [api for api in REQUIRED_APIS if counts.get(api, 0) < minimum]
        status = "brak " + ", ".join(missing) if missing else "komplet"
        print(f"Pokrycie trybu {fps} FPS: {format_coverage(counts, expected)}. {status}.")
        incomplete = incomplete or bool(missing)
    if unknown:
        print(f"Zgodność trybu A/B: UNVERIFIED. Bez potwierdzonego celu FPS: {format_coverage(unknown)}.")
    return incomplete


def read_display_settings(report):
    display = report.get("display")
    if not isinstance(display, dict):
        return (None,) * len(DISPLAY_FIELDS)
    width, height, quality, vsync, fullscreen, refresh_rate = (display.get(field) for field in DISPLAY_FIELDS)
    return (
        width if type(width) is int and width > 0 else None,
        height if type(height) is int and height > 0 else None,
        (quality.strip() or None) if isinstance(quality, str) else None,
        vsync if type(vsync) is int and vsync >= 0 else None,
        fullscreen if fullscreen in KNOWN_FULLSCREEN_MODES else None,
        refresh_rate if is_positive_finite_number(refresh_rate) else None,
    )


def read_window_settings(report):
    if "options" in report.duplicate_keys:
        raise ValueError("powielone pole 'options'")
    # Parser PC zapisuje options: null, gdy run.json nie zawiera deklaracji.
    options = report_object(report, "options", optional=True)
    metrics = report["metrics"]
    seconds, warmup = options.get("seconds"), metrics.get("warmup_s")
    for source, field, key in zip((options, metrics), ("seconds", "warmup_s"), WINDOW_FIELDS):
        if field in getattr(source, "duplicate_keys", ()):
            raise ValueError(f"powielone pole {key!r}")
    if "seconds" in options and not is_positive_finite_number(seconds):
        raise ValueError(f"options.seconds = {json.dumps(seconds)}. Wymagana dodatnia, skończona liczba")
    if "warmup_s" in metrics and not (is_finite_number(warmup) and warmup >= 0):
        raise ValueError(f"metrics.warmup_s = {json.dumps(warmup)}. Wymagana nieujemna, skończona liczba")
    if seconds is not None and warmup is not None and warmup >= seconds:
        raise ValueError(f"metrics.warmup_s = {warmup}, options.seconds = {seconds}. "
                         "Rozgrzewka musi być krótsza od całego pomiaru")
    return seconds, warmup


def report_settings_agreement(mode_settings, fields, label):
    statuses = set()
    for fps, runs in sorted(mode_settings.items()):
        for index, field in enumerate(fields):
            prefix = f"Zgodność {label} A/B dla {fps} FPS, {field}"
            known = [(run, api, settings[index]) for run, api, settings in runs
                     if settings[index] is not None]
            unknown = [run for run, _, settings in runs if settings[index] is None]
            both_apis = len({api for _, api, _ in known}) == len(REQUIRED_APIS)
            values = {value for _, _, value in known}
            if len(values) > 1:
                statuses.add("NIEZGODNE")
                print(f"{prefix}: NIEZGODNE.")
                for run, api, value in known:
                    print(f"- {run} ({api}): {field} = {json.dumps(value, ensure_ascii=False)}")
            elif both_apis and not unknown:
                print(f"{prefix}: ZGODNE. {json.dumps(next(iter(values)), ensure_ascii=False)}.")
            if unknown:
                statuses.add("UNVERIFIED")
                print(f"{prefix}: UNVERIFIED. Brak poprawnej wartości: {', '.join(unknown)}.")
    return statuses


def read_budget_settings(report, verdict):
    for field in ("class", "checks"):
        if field in report.duplicate_keys:
            raise ValueError(f"powielone pole {field!r}")
    budget_class = report_object(report, "class", optional=True)
    if "name" in getattr(budget_class, "duplicate_keys", ()):
        raise ValueError("powielone pole 'class.name'")
    name = budget_class.get("name")
    if "name" in budget_class and (not isinstance(name, str) or not name.strip()):
        raise ValueError("pole 'class.name' musi być niepustym tekstem")

    checks = None
    if "checks" in report:
        if not isinstance(report["checks"], list):
            raise ValueError("pole 'checks' musi być tablicą")
        checks = {}
        for index, check in enumerate(report["checks"]):
            if not isinstance(check, JsonObject):
                raise ValueError(f"checks[{index}] musi być obiektem JSON")
            for field in ("metric", "max_effective", "max"):
                if field in check.duplicate_keys:
                    raise ValueError(f"powielone pole 'checks[{index}].{field}'")
            metric = check.get("metric")
            if not isinstance(metric, str) or not metric.strip():
                raise ValueError(f"checks[{index}].metric musi być niepustym tekstem")
            if metric in checks:
                raise ValueError(f"powtórzona metryka w 'checks': {metric!r}")
            field = "max_effective" if "max_effective" in check else "max"
            limit = check.get(field)
            if not is_finite_number(limit):
                raise ValueError(f"checks[{index}].{field} dla {metric!r} musi być skończoną liczbą")
            checks[metric] = limit

    if verdict == "NO_BUDGET":
        if name is not None or checks:
            raise ValueError("werdykt NO_BUDGET jest sprzeczny z deklaracją budżetu")
        return "NO_BUDGET", None, None
    mode = "budżetowy" if name is not None or checks is not None else None
    return mode, name, checks


def report_budget_agreement(mode_budgets):
    statuses = set()
    for fps, runs in sorted(mode_budgets.items()):
        modes = [(run, api, (mode,)) for run, api, (mode, _, _) in runs]
        statuses.update(report_settings_agreement({fps: modes}, ("tryb werdyktu",), "budżetu"))
        budget_runs = [(run, api, name, checks) for run, api, (mode, name, checks) in runs
                       if mode != "NO_BUDGET"]
        if not budget_runs:
            continue
        metrics = sorted({metric for _, _, _, checks in budget_runs for metric in (checks or {})})
        settings = [
            (run, api, (name, None if checks is None else "zadeklarowane",
                        *(None if checks is None else checks.get(metric, "(brak metryki)")
                          for metric in metrics)))
            for run, api, name, checks in budget_runs
        ]
        fields = ("class.name", "checks", *(f"checks.{metric}" for metric in metrics))
        statuses.update(report_settings_agreement({fps: settings}, fields, "budżetu"))
    return statuses


def parse_expected_mode(value):
    try:
        fps, repetitions = map(int, value.split("="))
        if (fps != -1 and fps <= 0) or repetitions <= 0:
            raise ValueError
    except ValueError:
        raise argparse.ArgumentTypeError(
            "podaj FPS=POWTÓRZENIA, z celem -1 lub dodatnim FPS oraz dodatnią liczbą powtórzeń"
        ) from None
    return fps, repetitions


def main():
    parser = argparse.ArgumentParser(
        description=__doc__,
        epilog="Kod 0: pokrycie obu API, komplet znanych trybów FPS oraz zgodne znane etykiety i skróty danych oraz EXE. "
               "Plan sprawdza także zgodność rozdzielczości, tieru, VSync, trybu okna, odświeżania (Hz) i wymaganej deklaracji "
               "-scene i warunków jazdy (-stream, -autopilot, -speed) dla zadeklarowanych celów FPS, "
               "deklarację -trailer dla każdego znanego celu FPS, "
               "czas całkowity, efektywną rozgrzewkę i podstawę werdyktu budżetu dla każdego znanego celu FPS "
               "oraz CPU i GPU całego zestawu. "
               "Brak danych opcjonalnych: UNVERIFIED. "
               "Kod 2: brak wymaganego pomiaru, różne ustawienia obrazu, sceny lub jazdy, etykiety, skróty lub sprzęt "
               "albo rozbieżne lub błędne deklaracje okna, budżetu lub metadane.",
    )
    parser.add_argument("root", nargs="?", type=Path, default=DEFAULT_ROOT,
                        help="katalog zestawu A/B zawierający podkatalogi przebiegów")
    parser.add_argument("--expect", action="append", type=parse_expected_mode, default=[],
                        metavar="FPS=POWTÓRZENIA",
                        help="minimum odrębnych pomiarów na API i cel FPS z wymaganym p99, "
                             "dodatnimi, spójnymi statystykami czasu klatki i dodatnią całkowitą "
                             "liczbą klatek w oknie oraz kontrolą zapisanej metryki >100 ms")
    args = parser.parse_args()
    plan = dict(args.expect)
    if len(plan) != len(args.expect):
        parser.error("--expect można podać tylko raz dla danego celu FPS")
    root = args.root
    columns = ("run", "API (run.json)", "werdykt", "klatki", "p50", "p95", "p99", "max",
               ">100ms", "private MB", "VRAM MB", "CPU p50", "GPU p50", "cel FPS", "buildLabel")
    if plan:
        columns += tuple(f"display.{field}" for field in DISPLAY_FIELDS)

    counts = dict.fromkeys(REQUIRED_APIS, 0)
    mode_counts = {}
    mode_displays = {}
    mode_scenes = {}
    mode_drives = {}
    mode_windows = {}
    window_errors = []
    mode_budgets = {}
    budget_errors = []
    scene_errors = {}
    report_groups = {}
    rows = []
    report_errors = 0
    sample_errors = []
    valid_report_count = 0
    build_labels = set()
    unlabeled_count = 0
    hash_runs = {field: {} for field, *_ in HASH_FIELDS}
    hardware_runs = []
    meta_errors = []
    for report_path in sorted(root.glob("*/pc-report.json")):
        run = report_path.parent.name
        try:
            payload = report_path.read_text(encoding="utf-8")
            report = read_plan_report(payload) if plan else json.loads(payload)
            api, verdict, build_label, target_fps, *metrics = read_measurement(report, plan=bool(plan))
            if plan:
                identity = report_identity(report)
        except (OSError, ValueError, RecursionError) as error:
            detail = f"BŁĄD: {report_path} ({type(error).__name__}: {error})"
            detail = " ".join(detail.splitlines()).replace("|", "&#124;")
            rows.append((run, None, detail) + (None,) * (len(columns) - 3))
            report_errors += 1
            continue

        label_cell = (
            " ".join(build_label.splitlines()).replace("|", "&#124;") if build_label else "UNVERIFIED"
        )
        fps_cell = "UNVERIFIED" if target_fps is None else target_fps
        display_settings = read_display_settings(report) if plan else ()
        display_cells = ["UNVERIFIED" if value is None else str(value) for value in display_settings]
        if display_settings and display_settings[2] is not None:
            display_cells[2] = json.dumps(display_settings[2], ensure_ascii=False).replace("|", "&#124;")
        rows.append((run, api, verdict, *metrics, fps_cell, label_cell, *display_cells))
        if verdict != "INVALID" and isinstance(api, str):
            # Unity zapisuje np. "Direct3D 11.0 [level 11.1]" i "Direct3D 12 [level 12.1]".
            match = re.match(r"Direct3D\s*(11|12)(?=$|[\s.])", api.strip(), re.IGNORECASE)
            if match:
                if plan:
                    window = report["metrics"]
                    frames = window.get("frames_window")
                    invalid_frames = type(frames) is not int or frames <= 0
                    if invalid_frames:
                        value = json.dumps(frames) if "frames_window" in window else "(brak pola)"
                        sample_errors.append(
                            f"Ostrzeżenie: {report_path} pominięto w pokryciu A/B. "
                            f"metrics.frames_window = {value}. Wymagana dodatnia liczba całkowita."
                        )
                    frame_error = frame_statistics_error(window.get("frame_ms") or {})
                    if frame_error:
                        sample_errors.append(
                            f"Ostrzeżenie: {report_path} pominięto w pokryciu A/B. {frame_error}"
                        )
                    if invalid_frames or frame_error:
                        continue
                api_key = f"Direct3D{match[1]}"
                valid_report_count += 1
                if plan:
                    hardware_runs.append((report_path, api_key, report["system"]))
                    if target_fps is not None:
                        try:
                            window_settings = read_window_settings(report)
                        except ValueError as error:
                            window_errors.append(f"BŁĄD: {report_path} ({run}, {target_fps} FPS): {error}.")
                        else:
                            mode_windows.setdefault(target_fps, []).append((run, api_key, window_settings))
                        try:
                            budget_settings = read_budget_settings(report, verdict)
                        except ValueError as error:
                            budget_errors.append(f"BŁĄD: {report_path} ({run}, {target_fps} FPS): {error}.")
                        else:
                            mode_budgets.setdefault(target_fps, []).append((run, api_key, budget_settings))
                if target_fps in plan:
                    mode_displays.setdefault(target_fps, []).append((run, api_key, display_settings))
                runs = report_groups.setdefault(identity, []) if plan else []
                if not runs:
                    counts[api_key] += 1
                    mode = mode_counts.setdefault(target_fps, {})
                    mode[api_key] = mode.get(api_key, 0) + 1
                runs.append(run)
                if build_label is None:
                    unlabeled_count += 1
                else:
                    build_labels.add(build_label)
                meta_path = report_path.with_name("pc-metrics-meta.json")
                try:
                    meta = read_metadata(meta_path)
                except (OSError, ValueError, RecursionError) as error:
                    meta_errors.append(f"BŁĄD: {meta_path} ({type(error).__name__}: {error})")
                    continue
                if plan and target_fps is not None:
                    planned_mode = target_fps in plan
                    location = f"BŁĄD: {meta_path} ({run}, {target_fps} FPS)"
                    try:
                        arguments = read_declared_arguments(meta, required=planned_mode)
                    except ValueError as error:
                        errors = scene_errors.setdefault(target_fps, []) if planned_mode else meta_errors
                        errors.append(f"{location}: {error}.")
                    else:
                        drive = {}
                        if planned_mode:
                            try:
                                scene = read_flag(arguments, "-scene", required=True)
                            except ValueError as error:
                                scene_errors.setdefault(target_fps, []).append(f"{location}: {error}.")
                            else:
                                mode_scenes.setdefault(target_fps, []).append((run, api_key, scene))
                                try:
                                    drive.update(read_drive_settings(arguments))
                                except ValueError as error:
                                    meta_errors.append(f"{location}: {error}.")
                        try:
                            drive["-trailer"] = read_trailer_declaration(arguments)
                        except ValueError as error:
                            meta_errors.append(f"{location}: {error}.")
                        mode_drives.setdefault(target_fps, []).append((run, api_key, drive))
                for field, _, pattern, requirement in HASH_FIELDS:
                    if plan and field in meta.duplicate_keys:
                        meta_errors.append(f"BŁĄD: {meta_path} ({run}): powielone pole {field!r}.")
                        continue
                    if field not in meta:
                        continue
                    digest = meta[field]
                    if not isinstance(digest, str) or not re.fullmatch(pattern, digest):
                        meta_errors.append(f"BŁĄD: {meta_path} (ValueError: pole {field!r} musi zawierać {requirement})")
                        continue
                    hash_runs[field].setdefault(digest.lower(), []).append(run)

    print("| " + " | ".join(columns) + " |")
    print("|" + "---|" * len(columns))
    for row in rows:
        print("| " + " | ".join(map(format_cell, row)) + " |")
    log = root / "d3d-ab.log"
    if log.exists():
        print()
        for line in log.read_text(encoding="utf-8-sig").splitlines():
            if "-quit" in line:
                print("- " + line)

    print()
    if report_errors:
        print(f"Ostrzeżenie: liczba błędnych raportów pc-report.json pominiętych w pokryciu A/B: {report_errors}.")
    for error in sample_errors:
        print(error)
    for (kind, *_), runs in report_groups.items():
        if len(runs) > 1:
            description = (
                "raporty z tego samego śladu (SHA-256 run.json i frames.csv)"
                if kind == "trace" else "identyczne raporty pc-report.json"
            )
            print(f"Ostrzeżenie: {description} liczone raz w pokryciu A/B: " + ", ".join(runs))
    print("Pokrycie A/B: " + format_coverage(counts))
    incomplete_modes = report_mode_coverage(mode_counts, plan)
    display_statuses = report_settings_agreement(
        mode_displays, tuple(f"display.{field}" for field in DISPLAY_FIELDS), "obrazu"
    )
    for error in window_errors:
        print(error)
    window_statuses = report_settings_agreement(mode_windows, WINDOW_FIELDS, "okna pomiarowego")
    for error in budget_errors:
        print(error)
    budget_statuses = report_budget_agreement(mode_budgets)
    missing = [api for api, count in counts.items() if count == 0]
    mixed = len(build_labels) > 1
    if mixed:
        print("Zgodność etykiet A/B: NIEZGODNE. Ważne pomiary mają różne etykiety buildu.")
    elif unlabeled_count:
        print(f"Zgodność etykiet A/B: UNVERIFIED. Ważne pomiary bez etykiety buildu: {unlabeled_count}.")
    elif not missing:
        print("Zgodność etykiet A/B: ZGODNE.")
    for error in meta_errors:
        print(error)
    for errors in scene_errors.values():
        for error in errors:
            print(error)
    mixed_scenes = report_scene_agreement(mode_scenes, scene_errors)
    drive_statuses = report_drive_agreement(mode_drives)
    hash_statuses = {
        report_hash_agreement(field, label, hash_runs[field], valid_report_count, not missing)
        for field, label, *_ in HASH_FIELDS
    }
    hardware_statuses = report_hardware_agreement(hardware_runs, not missing) if plan else set()
    if missing:
        print("Zestaw A/B niekompletny. Brak ważnych pomiarów dla: " + ", ".join(missing))
    elif incomplete_modes:
        print("Zestaw A/B niekompletny. Brak ważnych pomiarów w części trybów FPS.")
    if "NIEZGODNE" in display_statuses:
        print("Zestaw A/B niekompletny. Rozbieżne ustawienia obrazu w planie.")
    if mixed_scenes or scene_errors:
        print("Zestaw A/B niekompletny. Rozbieżna lub błędna deklaracja sceny w planie.")
    if "NIEZGODNE" in drive_statuses:
        print("Zestaw A/B niekompletny. Rozbieżne deklaracje warunków jazdy w planie.")
    if "NIEZGODNE" in window_statuses or window_errors:
        print("Zestaw A/B niekompletny. Rozbieżne lub błędne deklaracje okna pomiarowego w planie.")
    if hardware_statuses & {"NIEZGODNE", "BŁĄD"}:
        print("Zestaw A/B niekompletny. Rozbieżne lub błędne dane sprzętu w planie.")
    if "NIEZGODNE" in budget_statuses or budget_errors:
        print("Zestaw A/B niekompletny. Rozbieżne lub błędne deklaracje budżetu w planie.")
    agreement_statuses = (
        hash_statuses | display_statuses | hardware_statuses | drive_statuses | window_statuses | budget_statuses
    )
    if (mixed or mixed_scenes or agreement_statuses & {"NIEZGODNE", "BŁĄD"} or meta_errors or scene_errors
            or window_errors or budget_errors or missing or incomplete_modes):
        return 2
    if unlabeled_count or "UNVERIFIED" in agreement_statuses or None in mode_counts:
        print("Pokrycie obu API kompletne.")
    else:
        print("Zestaw A/B kompletny.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
