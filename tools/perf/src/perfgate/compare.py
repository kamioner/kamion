"""Porównanie dwóch przebiegów (przed/po, telefon A vs B) — bootstrap.

Metoda (udokumentowana też w README): dla każdej metryki M bierzemy różnicę
d = M(B) - M(A). Dla skoków czasu klatki losujemy bloki zaobserwowanych
przejść. Dla pozostałych metryk losujemy pojedyncze klatki. Powtarzamy
losowanie ze zwracaniem osobno dla obu przebiegów, a CI 95 % to percentyle
[2.5, 97.5] rozkładu różnic. Regresja oznacza wzrost metryki (dla FPS spadek)
z całym przedziałem po stronie regresji. Założenia opisuje README.
"""

from __future__ import annotations

from dataclasses import dataclass

import numpy as np

from .metrics import percentile

TIME_METRICS = ("p50_ms", "p95_ms", "p99_ms", "max_ms", "gpu_p95_ms", "pacing_mad_ms")
PCT_METRICS = ("over_1_5x_pct", "janky_pct", "alternation_pct")
FPS_METRICS = ("mean_fps",)
MIN_JUMP_TRANSITIONS = 4


@dataclass
class MetricComparison:
    name: str
    a: float | None
    b: float | None
    diff: float | None
    ci95_lo: float | None
    ci95_hi: float | None
    verdict: str  # "regression" | "improvement" | "no-significant-difference" | "no-data"


def _metric_from_frames(ft: np.ndarray, name: str, target_ms: float) -> float:
    if name == "p50_ms":
        return percentile(ft, 0.50)
    if name == "p95_ms":
        return percentile(ft, 0.95)
    if name == "p99_ms":
        return percentile(ft, 0.99)
    if name == "max_ms":
        return float(ft.max())
    if name == "mean_fps":
        return 1000.0 / float(ft.mean())
    if name == "pacing_mad_ms":
        return float(np.abs(ft - target_ms).mean())
    if name == "over_1_5x_pct":
        return 100.0 * float((ft > 1.5 * target_ms).mean())
    if name == "janky_pct":
        return 100.0 * float((ft > 2.0 * target_ms).mean())
    raise ValueError(f"nieznana metryka: {name}")


def _gpu_metric(gpu: np.ndarray, name: str) -> float:
    if name == "gpu_p95_ms":
        return percentile(gpu, 0.95)
    raise ValueError(f"nieznana metryka GPU: {name}")


def _bootstrap_jump_rates(jumps: np.ndarray, boot: int, rng: np.random.Generator) -> np.ndarray:
    """Losuje kołowe bloki wskaźników skoku i zachowuje liczbę przejść."""
    n = len(jumps)
    # Heurystyka: co najmniej dwa wskaźniki w bloku i dwa pełne bloki w replice.
    block_size = min(n // 2, max(2, int(np.ceil(np.cbrt(n)))))
    full_blocks, tail = divmod(n, block_size)
    starts = np.arange(n)
    # Sumy bloków z każdego startu. Zawijają się gotowe wskaźniki, więc
    # sklejenie bloków nie tworzy nowych przejść pomiędzy klatkami.
    prefix = np.concatenate(([0], np.cumsum(np.concatenate((jumps, jumps[:block_size])))))
    block_counts = prefix[starts + block_size] - prefix[starts]
    tail_counts = prefix[starts + tail] - prefix[starts]
    rates = np.empty(boot)
    for i in range(boot):
        indices = rng.integers(0, n, full_blocks + bool(tail))
        count = block_counts[indices[:full_blocks]].sum()
        if tail:
            count += tail_counts[indices[-1]]
        rates[i] = 100.0 * (count / n)
    return rates


def compare_runs(
    ft_a: np.ndarray,
    ft_b: np.ndarray,
    target_ms: float,
    gpu_a: np.ndarray | None = None,
    gpu_b: np.ndarray | None = None,
    boot: int = 20000,
    seed: int = 20261113,
    metrics: tuple[str, ...] | None = None,
) -> list[MetricComparison]:
    """Bootstrapowe CI różnicy metryk między przebiegem A (baza) i B."""
    rng = np.random.default_rng(seed)
    ft_a = np.asarray(ft_a, dtype=float)
    ft_b = np.asarray(ft_b, dtype=float)
    names = metrics or tuple(dict.fromkeys(FPS_METRICS + TIME_METRICS + PCT_METRICS))
    results: list[MetricComparison] = []
    for name in names:
        if name == "alternation_pct":
            jumps_a = np.abs(np.diff(ft_a)) >= 0.5 * target_ms
            jumps_b = np.abs(np.diff(ft_b)) >= 0.5 * target_ms
            a_val = 100.0 * float(jumps_a.mean()) if len(jumps_a) else None
            b_val = 100.0 * float(jumps_b.mean()) if len(jumps_b) else None
            if min(len(jumps_a), len(jumps_b)) < MIN_JUMP_TRANSITIONS:
                diff = b_val - a_val if a_val is not None and b_val is not None else None
                results.append(MetricComparison(name, a_val, b_val, diff, None, None, "no-data"))
                continue
            diffs = _bootstrap_jump_rates(jumps_b, boot, rng) - _bootstrap_jump_rates(jumps_a, boot, rng)
        elif name == "gpu_p95_ms":
            if gpu_a is None or gpu_b is None or not len(gpu_a) or not len(gpu_b):
                results.append(MetricComparison(name, None, None, None, None, None, "no-data"))
                continue
            a_val = _gpu_metric(gpu_a, name)
            b_val = _gpu_metric(gpu_b, name)
            diffs = np.empty(boot)
            for i in range(boot):
                ra = gpu_a[rng.integers(0, len(gpu_a), len(gpu_a))]
                rb = gpu_b[rng.integers(0, len(gpu_b), len(gpu_b))]
                diffs[i] = _gpu_metric(rb, name) - _gpu_metric(ra, name)
        else:
            if not len(ft_a) or not len(ft_b):
                results.append(MetricComparison(name, None, None, None, None, None, "no-data"))
                continue
            a_val = _metric_from_frames(ft_a, name, target_ms)
            b_val = _metric_from_frames(ft_b, name, target_ms)
            diffs = np.empty(boot)
            for i in range(boot):
                ra = ft_a[rng.integers(0, len(ft_a), len(ft_a))]
                rb = ft_b[rng.integers(0, len(ft_b), len(ft_b))]
                diffs[i] = _metric_from_frames(rb, name, target_ms) - _metric_from_frames(
                    ra, name, target_ms
                )
        lo, hi = np.percentile(diffs, [2.5, 97.5])
        is_time = name in TIME_METRICS or name == "gpu_p95_ms" or name in PCT_METRICS
        if lo > 0:
            verdict = "regression" if is_time else "improvement"
        elif hi < 0:
            verdict = "improvement" if is_time else "regression"
        else:
            verdict = "no-significant-difference"
        results.append(
            MetricComparison(
                name=name,
                a=a_val,
                b=b_val,
                diff=b_val - a_val,
                ci95_lo=float(lo),
                ci95_hi=float(hi),
                verdict=verdict,
            )
        )
    return results
