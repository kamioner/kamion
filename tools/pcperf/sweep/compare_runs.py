"""Porównanie dwóch katalogów sweep. Kody 0 zgodne, 1 różnice, 2 brak wiarygodnych danych."""

import argparse
import json
from pathlib import Path

if __package__:
    from . import analyze
else:
    import analyze


def route(arguments):
    if not isinstance(arguments, list) or not all(isinstance(a, str) for a in arguments):
        raise ValueError("route.arguments")
    flags = [a.casefold() for a in arguments]
    result = {}
    for key in ("scene", "route_s", "route", "autopilot", "speed"):
        flag = "-" + key
        if flag not in flags and key not in ("scene", "route_s"):
            continue
        if flags.count(flag) != 1:
            raise ValueError("route." + key)
        value = analyze.machine_name(next(iter(arguments[flags.index(flag) + 1:]), None))
        if value == analyze.UNVERIFIED or value.startswith("-"):
            raise ValueError("route." + key)
        if key in ("route_s", "speed"):
            try:
                value = float(value)
            except ValueError:
                raise ValueError("route." + key) from None
            if not analyze.finite_number(value):
                raise ValueError("route." + key)
        result["route." + key] = value
    return result


def read_run(folder):
    meta = json.loads((folder / "pc-metrics-meta.json").read_text(encoding="utf-8-sig"),
                      object_pairs_hook=analyze.JsonObject)
    if not isinstance(meta, dict) or meta.duplicate_names.intersection({"machine", "arguments"}):
        raise ValueError("pc-metrics-meta.json")
    context = route(meta.get("arguments"))
    context["machine"] = analyze.machine_name(meta.get("machine")).upper()
    run, _ = analyze.read_run_metadata(folder)
    (report, metrics, display, _), _ = analyze.select_report(
        folder, folder / "pc-report.json", folder / "pc-report-current.json")
    if report.get("verdict") == "INVALID":
        raise ValueError("verdict")
    api = analyze.graphics_api_family(analyze.graphics_api(run))
    if api != analyze.graphics_api_family(analyze.graphics_api(report)):
        raise ValueError("graphicsApi")
    context["graphicsApi"] = api
    source = run.get("display")
    if not isinstance(source, dict):
        raise ValueError("display")
    analyze.reject_duplicate_report_field(report, "display", "display")
    for key in ("width", "height", "qualityName", "fullScreenMode", "targetFrameRate", "vSyncCount"):
        analyze.reject_duplicate_report_field(display, key, key)
        value = display.get(key)
        if type(value) is not type(source.get(key)) or value != source.get(key):
            raise ValueError(key)
        if key in ("qualityName", "fullScreenMode"):
            value = analyze.machine_name(value)
        elif type(value) is not int or value < (0 if key == "vSyncCount" else 1):
            raise ValueError(key)
        context[key] = value
    for key, value in context.items():
        if value == analyze.UNVERIFIED:
            raise ValueError(key)
    frame = metrics.get("frame_ms") or {}
    analyze.reject_duplicate_report_field(frame, "p95", "frame_ms.p95")
    p95 = frame.get("p95")
    if not analyze.finite_number(p95) or p95 <= 0:
        raise ValueError("frame_ms.p95")
    return context, p95


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("A", type=Path)
    parser.add_argument("B", type=Path)
    parser.add_argument("--change", help="Opis celowej zmiany A/B. Nie wyłącza kontroli zgodności.")
    args = parser.parse_args(argv)
    result = {"change": args.change}
    runs = []
    errors = {}
    for label, folder in (("A", args.A), ("B", args.B)):
        try:
            runs.append(read_run(folder))
        except (OSError, ValueError, RecursionError, OverflowError) as error:
            errors[label] = str(error)
    if errors:
        print(json.dumps(dict(result, status="UNVERIFIED", errors=errors)))
        return 2
    (a, pa), (b, pb) = runs
    differences = {k: {"A": a.get(k), "B": b.get(k)}
                   for k in sorted(a.keys() | b.keys()) if a.get(k) != b.get(k)}
    if differences:
        print(json.dumps(dict(result, status="MISMATCH", differences=differences)))
        return 1
    print(json.dumps(dict(result, status="OK", p95_ms={"A": pa, "B": pb}, delta_p95_ms=pb - pa)))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
