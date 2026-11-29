"""Robocze rekomendacje na podstawie pełnych raportów pc-metrics."""

import argparse
import json
import math
import sys
from dataclasses import dataclass
from pathlib import Path


VALID = {"PASS", "FAIL", "INCOMPLETE", "NO_BUDGET"}
CITY_CAMERAS = {
    "bialystok-wygoda": ("roundabout_01_above", "roundabout_01_above"),
    "bialystok-bojary": ("route_s0612", "route_s0612"),
    "bialystok-maczka": ("route_s0440", "route_s0440"),
    "bialystok-mickiewicza": ("dw678_ciolkowskiego", "roundabout_03_above"),
    "bialystok-kleeberga": ("route_s0159", "route_s0159"),
    "knyszyn": ("gardens_tykocka_eye", "gardens_tykocka_eye"),
    "bialystok-krywlany": ("route_s0461", "route_s0461"),
    "monki": ("route_s0170", "route_s0170"),
    "bialystok-industrial-c": ("stretch_04", "stretch_04"),
}


class Missing(ValueError):
    """Brak danych wystarczających do danego wniosku."""


def read(path):
    try:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError) as error:
        raise Missing(f"{path.parent.name}/{path.name}: brak poprawnego pliku") from error
    if not isinstance(data, dict):
        raise Missing(f"{path}: oczekiwano obiektu JSON")
    return data


def get(data, *keys):
    for key in keys:
        if not isinstance(data, dict):
            return None
        data = data.get(key)
    return data


@dataclass
class Run:
    path: Path
    report: dict
    identity: tuple = ()
    window: tuple = ()

    @classmethod
    def load(cls, path):
        report = read(path)
        if (report.get("format") != "kamion/pc-report/1"
                or report.get("verdict") not in VALID
                or report.get("invalid_reasons")
                or get(report, "class", "context_mismatch")):
            raise Missing(f"{path.parent.name}: raport nieważny lub niezgodna klasa")
        return cls(path, report)

    @property
    def name(self):
        return self.path.parent.name

    @property
    def context(self):
        system, display = self.report.get("system"), self.report.get("display")
        return tuple(get(system, key) for key in ("cpu", "gpu", "graphicsApi")) + tuple(
            get(display, key) for key in ("width", "height", "vSyncCount", "fullScreenMode")
        )

    @property
    def gpu_family(self):
        gpu = (self.context[1] or "").upper()
        if "RTX 5070" in gpu:
            return "RTX"
        if "GTX 1070" in gpu or "GTX 1660" in gpu:
            return "GTX"
        return None

    def metric(self, field, stat="p95"):
        value = get(self.report, "metrics", *field.split("."), stat)
        if (type(value) not in (float, int) or not math.isfinite(value)
                or value <= 0):
            raise Missing(f"{self.name}: brak dodatniego {field}.{stat}")
        return value

    def loaded_scene(self, tile, tier):
        loads = get(self.report, "metrics", "region_load_s", "loads")
        scene = get(loads[0], "scene") if isinstance(loads, list) and loads else None
        world = "WorldC" if tile == "bialystok-industrial-c" else f"World_{tile}"
        if tier != "Low":
            world += "_High"
        return scene in (world, world + "_Tile")

    def geometry(self):
        return self.metric("tris"), self.metric("draw_calls")

    def timing(self):
        cpu, gpu = self.metric("cpu_main_ms"), self.metric("gpu_ms")
        return cpu, gpu


def compatible(a, b, *, same_build=True):
    if None in a.context or None in b.context or a.context != b.context:
        raise Missing(f"{a.name} / {b.name}: różny lub nieznany sprzęt, API lub tryb ekranu")
    if same_build and a.identity != b.identity:
        raise Missing(f"{a.name} / {b.name}: różne buildy")


class Results:
    def __init__(self, root):
        self.root = root
        self.runs = {}

    def load(self, name, scene, tier, fps, extra=None, folder="runs"):
        path = self.root / folder / name / "pc-report.json"
        if path in self.runs:
            return self.runs[path]
        run = Run.load(path)
        meta = read(path.with_name("pc-metrics-meta.json"))
        run.identity = tuple(meta.get(key) for key in ("buildGitSha", "contentHash", "exeSha256"))
        if not all(run.identity):
            raise Missing(f"{name}: brak pełnej tożsamości buildu")
        args = meta.get("arguments")
        if not isinstance(args, list) or len(args) % 2:
            raise Missing(f"{name}: brak poprawnych argumentów pomiaru")
        arguments = dict(zip(args[::2], args[1::2]))
        expected = {"-scene": scene, "-tier": tier, "-fps": str(fps), **(extra or {})}
        switches = {"-qacam", "-route_s", "-cam", "-stream", "-farRing", "-rq_lod",
                    "-rq_far", "-rq_mirror_main", "-rq_cardedge", "-lighting", "-pc_tiers"}
        class_name = {("Low", 30): "min", ("High", 60): "zalecany"}.get((tier, fps))
        if (any(arguments.get(key) != value for key, value in expected.items())
                or switches.intersection(arguments) != switches.intersection(expected)
                or (meta.get("class") or None) != class_name
                or get(run.report, "class", "name") != class_name
                or run.context[3:] != (1920, 1080, 0, "FullScreenWindow")
                or get(run.report, "display", "qualityName") != tier
                or get(run.report, "display", "targetFrameRate") != fps
                or not run.loaded_scene(scene, tier)
                or (folder == "runs" and get(run.report, "run", "label") != f"b11-{name}")):
            raise Missing(f"{name}: raport lub metadane odbiegają od matrycy")
        run.window = (arguments.get("-metricsSeconds"), arguments.get("-metricsWarmup"))
        if None in run.window:
            raise Missing(f"{name}: brak długości próby lub rozgrzewki")
        self.runs[path] = run
        return run

    def city(self, tile, high):
        tier, cap = ("High", 60) if high else ("Low", 30)
        return self.load(f"city-{tile}-{tier.lower()}{cap}", tile, tier, cap,
                         {"-qacam": CITY_CAMERAS[tile][0 if high else 1]})

    def cab(self, alias, high):
        tile, distance = {
            "bojary": ("bialystok-bojary", "612"), "maczka": ("bialystok-maczka", "440"),
            "mickiewicza": ("bialystok-mickiewicza", "2038"), "c": ("bialystok-industrial-c", "360"),
        }[alias]
        tier, cap = ("High", 60) if high else ("Low", 30)
        return self.load(f"cab-{alias}-{tier.lower()}{cap}", tile, tier, cap,
                         {"-cam": "cab", "-route_s": distance})

    def reference(self, tile):
        return self.load(f"ref-{tile}-high60", tile, "High", 60)

    def pair(self, domain, scene, common, off):
        failures = []
        for prefix, cap in (("ab-unc", 1000), ("ab", 60)):
            try:
                on = self.load(f"{prefix}-{domain}-on", scene, "High", cap, common)
                other = self.load(f"{prefix}-{domain}-off", scene, "High", cap, common | off)
                comparable_pair(on, other)
                on.timing()
                other.timing()
                return on, other, cap
            except Missing as error:
                failures.append(str(error))
        raise Missing(f"{domain}: {' / '.join(failures)}")


def comparable_pair(a, b):
    compatible(a, b)
    if a.window != b.window:
        raise Missing(f"{a.name} / {b.name}: różny czas pomiaru lub rozgrzewki")


def low_time(run):
    return run.metric("frame_ms", "p50") <= 33.4 and run.metric("frame_ms") <= 36


def city_budget(results):
    green, red, missing = [], [], []
    specs = [((tile, high), results.city) for tile in CITY_CAMERAS for high in (False, True)]
    specs += [((alias, True), results.cab) for alias in ("bojary", "maczka", "mickiewicza", "c")]
    specs += [((alias, False), results.cab) for alias in ("bojary", "c")]
    anchor = None
    for (tile, high), load in specs:
        try:
            run = load(tile, high)
            if anchor:
                comparable_pair(anchor, run)
            else:
                anchor = run
            tris, draws = run.geometry()
            frame = run.metric("frame_ms")
            if high:
                busy = tile in {"bialystok-wygoda", "bialystok-bojary", "bojary"}
                hard = tris > 6_000_000 or draws > (2800 if busy else 4000)
                soft = tris <= 6_000_000 and draws <= (2800 if busy else 2500)
                if run.gpu_family == "RTX" and not hard:
                    total = sum(run.timing())
                    hard |= total > 4.5
                    soft &= total <= 4.0
                elif run.gpu_family == "GTX" and not hard:
                    if frame > 18.5:
                        hard = True
                    else:
                        gpu = run.metric("gpu_ms")
                        hard = gpu > 13.5
                        soft &= gpu <= 12.5 and frame <= 16.7
                else:
                    soft = False
            else:
                hard = tris > 2_000_000 or draws > 2000 or frame > 36
                soft = tris <= 2_000_000 and draws <= 1600 and low_time(run)
            (red if hard else green if soft else missing).append(
                f"{run.name} ({tris:,.0f} tris, {draws:,.0f} DC, {frame:.2f} ms p95)"
            )
        except Missing as error:
            missing.append(str(error))
    if red:
        advice = "B + C do próby. Zacznij od B3/B1. Przekroczenia: " + "; ".join(red)
        try:
            on, off, _ = results.pair("cardedge", "bialystok-maczka", {"-qacam": "route_s0440"},
                                        {"-rq_cardedge": "0"})
            compatible(anchor, on)
            advice += f". VegCardEdge ON−OFF, GPU p95 {on.metric('gpu_ms') - off.metric('gpu_ms'):+.2f} ms do oceny B0."
        except Missing as error:
            advice += f". Koszt kart liści niedostępny ({error})."
        return advice
    if missing:
        return f"WSTRZYMAJ ({len(green)}/{len(specs)} w celu): " + "; ".join(missing)
    return f"A + C, {len(green)}/{len(specs)} przebiegów w celu. Sprawdź kadry Bojar i Wygody."


def low_bias(results):
    cases = {
        "wygoda": ("bialystok-wygoda", {"-qacam": "roundabout_01_above"},
                   lambda: results.city("bialystok-wygoda", False)),
        "bojary-cab": ("bialystok-bojary", {"-cam": "cab", "-route_s": "612"},
                       lambda: results.cab("bojary", False)),
        "mickiewicza": ("bialystok-mickiewicza", {"-qacam": "roundabout_03_above"},
                       lambda: results.city("bialystok-mickiewicza", False)),
    }
    base = {name: load() for name, (_, _, load) in cases.items()}
    anchor = base["wygoda"]
    for run in base.values():
        comparable_pair(anchor, run)
    details = []
    for variant, lod, far in (("A", "", ""), ("B", "0.75", "1200"), ("C", "0.5", "900")):
        target, over = True, False
        for name, (scene, extra, _) in cases.items():
            run = base[name]
            if variant != "A":
                run = results.load(f"{name}-{variant}", scene, "Low", 30,
                                   extra | {"-rq_lod": lod, "-rq_far": far}, "ab-low")
                comparable_pair(base[name], run)
            tris, draws = run.geometry()
            limit = 2_000_000 if variant == "C" or (variant == "A" and name == "bojary-cab") else 1_500_000
            draw_limit = 2000 if variant == "C" else 1600
            target &= tris <= limit and draws <= draw_limit and low_time(run)
            if variant == "A" and run.gpu_family == "RTX":
                target &= sum(run.timing()) <= 3.0
            over |= tris > 2_000_000 or draws > 2000 or run.metric("frame_ms") > 36
            details.append(f"{name}-{variant}: {tris:,.0f} tris, {draws:,.0f} DC, "
                           f"{1000 / run.metric('frame_ms', 'p99'):.1f} p1 FPS")
        if target:
            return f"{variant} mieści się w progach. Potwierdź widok w jeździe. " + ", ".join(details)
        if variant == "B" and not over:
            return "B pomiędzy progami. Powtórz pomiar lub sprawdź B3+B1. " + ", ".join(details)
    return "C poza celem. Przetestuj B z odchudzeniem miasta B3+B1. " + ", ".join(details)


def far_field(results, baseline):
    on, off, cap = results.pair("farring", "knyszyn-w", {"-qacam": "edge-north", "-stream": "1"},
                                {"-farRing": "off"})
    delta = on.metric("gpu_ms") - off.metric("gpu_ms")
    msg = f"{on.name} − {off.name}: GPU p95 {delta:+.2f} ms (limit {cap})."
    gtx = on.gpu_family == "GTX"
    if delta > max(0.4, 0.5 if gtx else 0.2):
        return f"C. {msg} Izoluj koszt pierścienia i lasu. B2 po potwierdzeniu kosztu lasu."
    if baseline is None:
        return f"C. {msg} Dołącz porównywalne raporty #10 przez --baseline10."
    tris, draws = on.geometry()
    no_regression = (delta <= 0.4 and tris <= 6_000_000 and draws <= 4000
                     and on.metric("frame_ms") <= 18.5)
    regressions = []
    for tile, alias in (("knyszyn-w", "knw"), ("dk65-07", "dk6507")):
        new = results.reference(tile)
        old = Run.load(baseline / f"pc-b10-{alias}-on" / "pc-report.json")
        try:
            compatible(on, new)
            compatible(new, old, same_build=False)
            if (not old.loaded_scene(tile, "High") or get(old.report, "display", "qualityName") != "High"
                    or get(old.report, "display", "targetFrameRate") != 60):
                raise Missing(f"{old.name}: oczekiwano {tile} High/60")
            for key in ("seconds", "warmupSeconds"):
                value = get(new.report, "options", key)
                if value is None or value != get(old.report, "options", key):
                    raise Missing(f"{old.name}: różna długość lub rozgrzewka")
        except Missing as error:
            return f"C. {msg} {error}."
        gpu_change = new.metric("gpu_ms") - old.metric("gpu_ms")
        no_regression &= (gpu_change <= (0.3 if gtx else 0.1)
                          and all(a <= b for a, b in zip(new.geometry(), old.geometry())))
        if gpu_change > (0.5 if gtx else 0.2):
            regressions.append(f"{tile}: GPU p95 {gpu_change:+.2f} ms")
    if regressions:
        return f"C. {msg} {', '.join(regressions)}. Izoluj warianty lasu, zacznij od B2; B1 przy dalszej regresji lub odrzuceniu kępek."
    if no_regression:
        return f"A. {msg} Oba porównania z #10 mieszczą się w progach. Potwierdź ciągłość horyzontu."
    return f"C. {msg} Wynik poza warunkami A. Powtórz lub izoluj przyczynę regresji."


def impostors(results):
    refs = [results.reference(tile) for tile in ("knyszyn-w", "dk65-07")]
    comparable_pair(*refs)
    field = "process.gpu_dedicated_mb"
    peak = max(run.metric(field, "peak") for run in refs)
    context = f"High, szczyt w ref: {peak:.1f} MB."
    try:
        high, ultra = [
            results.load(f"kozince-{tier.lower()}60", "dk65-07", tier, 60,
                         {"-qacam": "drive-kozince", "-lighting": "clear"}, "ab-impostor")
            for tier in ("High", "Ultra")
        ]
        compatible(refs[0], high)
        comparable_pair(high, ultra)
        high_peak, ultra_peak = (run.metric(field, "peak") for run in (high, ultra))
        context += f" Kozince High/Ultra {high_peak:.1f}/{ultra_peak:.1f} MB całego procesu."
        peak = max(peak, high_peak)
    except Missing as error:
        context += f" Porównanie Kozinców niedostępne ({error})."
    if peak > 5120:
        return f"Zdiagnozuj alokacje High przed zmianą mipów (limit 5120 MB). {context}"
    return f"Zachowaj limit mipów High warunkowo do odbioru obrazu. {context}"


def mirrors(results):
    on, off, cap = results.pair("mirror-floor", "bialystok-bojary", {"-cam": "cab", "-route_s": "612"},
                                {"-rq_mirror_main": "0"})
    delta = [a - b for a, b in zip(on.timing(), off.timing())]
    relative = [d / a for d, a in zip(delta, on.timing())]
    detail = (f"{on.name} − {off.name}: CPU {delta[0]:+.2f} ms ({relative[0]:+.1%}), "
              f"GPU {delta[1]:+.2f} ms ({relative[1]:+.1%}), p95, limit {cap}.")
    if max(relative) > 0.25 or (on.gpu_family == "GTX" and max(delta) > 1.5):
        return f"Przetestuj niższy próg 384 × 768. {detail} Potwierdź rozmiar RT i czytelność cofania."
    if max(on.timing()) > 18.5 or (cap == 60 and on.metric("frame_ms") > 18.5):
        return f"Zbadaj ciasny budżet High. {detail} Potwierdź rozmiar RT i koszt bez limitu."
    return f"Zachowaj próg warunkowo po weryfikacji rozmiaru RT i jakości szkła. {detail}"


def audit(path):
    paths = [path] if path.is_file() else sorted(path.rglob("pc-report.json"))
    if not paths:
        raise Missing(f"{path}: brak pc-report.json")
    for report in paths:
        try:
            run = Run.load(report)
            p95, p99 = run.metric("frame_ms"), run.metric("frame_ms", "p99")
            print(f"{report.parent.name}: {run.report['verdict']}, p95 {p95:.2f} ms, p1 {1000 / p99:.1f} FPS")
        except Missing as error:
            print(f"Pomijam: {error}")


def main():
    if not sys.stdout.isatty():
        sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("results", type=Path, nargs="?", default=Path(__file__).with_name("results"))
    parser.add_argument("--baseline10", type=Path, help="katalog evidence buildu #10")
    parser.add_argument("--audit", type=Path, help="odczyt starszych raportów bez rekomendacji #11")
    args = parser.parse_args()
    if args.audit:
        try:
            audit(args.audit)
        except Missing as error:
            parser.error(str(error))
        return
    results = Results(args.results)
    print("Build #11 — rekomendacje robocze (WORKING_VALUE), kadry do osobnego odbioru")
    if not (args.results / "runs").is_dir():
        print(f"WSTRZYMAJ pięć decyzji — brak katalogu {args.results / 'runs'}.")
        return
    for title, decide in (
        ("Budżet miasta", lambda: city_budget(results)),
        ("PC Low", lambda: low_bias(results)),
        ("Daleki plan", lambda: far_field(results, args.baseline10)),
        ("VRAM impostorów High", lambda: impostors(results)),
        ("RT lusterek klasy II", lambda: mirrors(results)),
    ):
        try:
            outcome = decide()
        except Missing as error:
            outcome = f"WSTRZYMAJ — {error}"
        print(f"{title}: {outcome}")


if __name__ == "__main__":
    main()
