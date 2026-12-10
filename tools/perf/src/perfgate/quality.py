"""Wykrywanie pomiarów do odrzucenia (rozszerzenie c) — tylko z logów/artefaktów.

Progi (źródła: zadanie M38 + HANDOVER.md „telefon własiciela: >= 40 %, < 36 °C”):
- bateria < 40 % (battery.txt `level:`) -> odrzucić;
- temperatura startowa > 36.0 °C -> odrzucić (pierwsza próbka temp= z [DIAG],
  awaryjnie battery.txt `temperature:`/10);
- telefon zablokowany / ekran wyłączony -> odrzucić: wykrywane jako
  utrzymane 0 <= fps < 1.0 w ciągłym odcinku [DIAG] (>= 30 s) albo
  brak klatek w CSV po warm-up;
- ujemny FPS w [DIAG] -> odrzucić (wadliwy odczyt, przerywa odcinek niskiego FPS);
- thermal status >= 3 (SEVERE) w którejkolwiek próbce -> odrzucić (pomiar
  pod throttlingiem).
- jawnie niepoprawne pole thermal -> odrzucić (wadliwy odczyt DIAG).

Każdy powód ma dowód (konkretny wiersz/liczba). Brak danych = brak werdyktu
(nie zgadujemy).
"""

from __future__ import annotations

from dataclasses import dataclass, field
from itertools import pairwise
from math import isfinite

from .formats import DiagSample

BATTERY_MIN_LEVEL_PCT = 40
START_TEMP_MAX_C = 36.0
THERMAL_SEVERE = 3
SCREEN_OFF_FPS_MAX = 1.0
SCREEN_OFF_MIN_SPAN_S = 30.0
# DiagnosticsSampler.SummaryInterval (5 s) + jeden krok zapisu t={0:F0}s.
DIAG_MAX_GAP_S = 6.0


@dataclass
class QualityVerdict:
    valid: bool
    reasons: list[str] = field(default_factory=list)
    evidence: list[str] = field(default_factory=list)
    warnings: list[str] = field(default_factory=list)


def _screen_off_interval(diags: list[DiagSample]) -> tuple[float, float, float] | None:
    """Zwróć początek, koniec i maksymalny FPS pierwszego odcinka spełniającego próg."""
    interval: list[tuple[float, float]] = []
    for diag in diags:
        t_s = diag.t_s
        fps = diag.get_float("fps")
        below_threshold = (
            isfinite(t_s) and fps is not None and 0 <= fps < SCREEN_OFF_FPS_MAX
        )
        if not below_threshold or (interval and not 0 < t_s - interval[-1][0] <= DIAG_MAX_GAP_S):
            if interval and interval[-1][0] - interval[0][0] >= SCREEN_OFF_MIN_SPAN_S:
                break
            interval.clear()
        if below_threshold:
            interval.append((t_s, fps))

    if interval:
        start_s, end_s = interval[0][0], interval[-1][0]
        if end_s - start_s >= SCREEN_OFF_MIN_SPAN_S:
            return start_s, end_s, max(fps for _, fps in interval)
    return None


def check_run_quality(run: dict, warmup_s: float = 5.0) -> QualityVerdict:
    """run = wynik formats.load_run_dir(). Zwraca werdykt + dowody."""
    verdict = QualityVerdict(valid=True)

    battery = run.get("battery")
    if battery and battery["level_pct"] < BATTERY_MIN_LEVEL_PCT:
        verdict.valid = False
        verdict.reasons.append(
            f"bateria {battery['level_pct']} % < {BATTERY_MIN_LEVEL_PCT} %"
        )
        verdict.evidence.append(f"battery.txt: level: {battery['level_pct']}")

    diags = run.get("diags") or []
    start_temp = None
    for diag in diags:
        temp = diag.get_float("temp")
        if temp is not None and isfinite(temp):
            start_temp = temp
            verdict.evidence.append(
                f"temperatura startowa z [DIAG]: t={diag.t_s:g}s temp={temp:.1f}C"
            )
            break
    if start_temp is None and battery:
        start_temp = battery["temperature_c"]
        verdict.evidence.append(f"temperatura startowa z battery.txt: {start_temp:.1f} °C")
    if start_temp is not None and start_temp > START_TEMP_MAX_C:
        verdict.valid = False
        verdict.reasons.append(
            f"temperatura startowa {start_temp:.1f} °C > {START_TEMP_MAX_C:.1f} °C"
        )

    if diags:
        for previous, current in pairwise(diags):
            gap_s = current.t_s - previous.t_s
            if isfinite(gap_s) and gap_s > DIAG_MAX_GAP_S:
                verdict.warnings.append(
                    "UNVERIFIED: ciągłość niskiego FPS w [DIAG] "
                    f"t={previous.t_s:g}..{current.t_s:g}s "
                    f"(odstęp {gap_s:g} s > {DIAG_MAX_GAP_S:g} s)"
                )

        severe_found = False
        for diag in diags:
            fps = diag.get_float("fps")
            if fps is not None and fps < 0:
                verdict.valid = False
                verdict.reasons.append("ujemny FPS w [DIAG]")
                verdict.evidence.append(f"[DIAG] t={diag.t_s:g}s fps={diag.fields['fps']}")

            raw = diag.fields.get("thermal")
            if raw is None or raw == "-":
                continue
            status = diag.get_thermal_status()
            if status is None:
                verdict.valid = False
                verdict.reasons.append("niepoprawny status termiczny w [DIAG]")
                verdict.evidence.append(f"[DIAG] t={diag.t_s:g}s thermal={raw!r}")
            elif status >= THERMAL_SEVERE and not severe_found:
                severe_found = True
                verdict.valid = False
                verdict.reasons.append(f"thermal status {status} (SEVERE+) od t={diag.t_s:g} s")
                verdict.evidence.append(f"[DIAG] t={diag.t_s:g}s thermal={status}")
        screen_off = _screen_off_interval(diags)
        if screen_off is not None:
            start_s, end_s, max_fps = screen_off
            verdict.valid = False
            verdict.reasons.append(
                f"fps < {SCREEN_OFF_FPS_MAX} przez całe {end_s - start_s:.0f} s — ekran wyłączony / telefon zablokowany"
            )
            verdict.evidence.append(f"[DIAG] t={start_s:.0f}..{end_s:.0f}s fps max={max_fps:.2f}")

    frames = run.get("frames")
    if frames is not None and not any(row.t_s >= warmup_s for row in frames):
        verdict.valid = False
        verdict.reasons.append(
            f"brak klatek w frametimes.csv po warm-up (t_s >= {warmup_s:g} s: 0 klatek)"
        )
        verdict.evidence.append(f"frametimes.csv: liczba wszystkich próbek = {len(frames)}")

    return verdict
