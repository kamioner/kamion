"""B-210. Porównanie dwóch bboxów EPSG:2180 na wspólnej siatce każdej warstwy.

Przykład: python -m tools.worldgen.qa.seam_coverage_delta --region dw670-07
  --before 752395 634111 754443 636159 --after 752427 634111 754475 636159
  --counties prg.geojson --NMT nmt.tif --ORTO rgb.tif --NMPT evrf.tif
  --NMPT_KRON86 kron.tif

GeoJSON w metrach EPSG:2180, properties.teryt jako tekst. NMPT oznacza
PL-EVRF2007-NH, NMPT_KRON86 oznacza PL-KRON86-NH. Datum deklaruje dostawca.
CSV na stdout. Brak pliku warstwy oznacza brak pomiaru (puste pola).
"""
import argparse
import csv
import json
import math
import sys
from contextlib import ExitStack
from pathlib import Path

import numpy as np
import rasterio
from rasterio.windows import Window, from_bounds
from shapely.geometry import box, shape

LAYERS = ("NMT", "ORTO", "NMPT", "NMPT_KRON86")


def coverage(bounds, datasets):
    """Suma logiczna masek arkuszy. Poza arkuszami pozostaje luka."""
    grid = datasets[0].transform
    windows = []
    for src in datasets:
        t = src.transform
        if src.crs != rasterio.crs.CRS.from_epsg(2180) or t.b or t.d or t.a <= 0 or t.e >= 0:
            raise ValueError("Wymagany raster EPSG:2180 z północą u góry")
        if (t.a, t.e) != (grid.a, grid.e):
            raise ValueError("Różne rozdzielczości w warstwie")
        raw = from_bounds(*bounds, transform=t).flatten()
        if any(abs(x - round(x)) > 1e-6 for x in raw):
            raise ValueError("Granice bbox muszą leżeć na krawędziach pikseli")
        windows.append(Window(*map(round, raw)))

    width, height = windows[0].width, windows[0].height
    if not width or not height:
        raise ValueError("Pusty obrys")
    valid = 0
    # Paski ograniczają pamięć dla ORTO. Odczyt tylko części wspólnej
    # zapobiega traktowaniu pikseli poza plikiem jako ważnych.
    for y in range(0, height, 256):
        mask = np.zeros((min(256, height - y), width), dtype=bool)
        for src, win in zip(datasets, windows):
            left, top = win.col_off, win.row_off + y
            x0, y0 = max(0, left), max(0, top)
            x1, y1 = min(src.width, left + width), min(src.height, top + len(mask))
            if x1 <= x0 or y1 <= y0:
                continue
            part = Window(x0, y0, x1 - x0, y1 - y0)
            mask[y0-top:y1-top, x0-left:x1-left] |= src.dataset_mask(window=part) != 0
        valid += int(mask.sum())
    total = width * height
    return 100 * valid / total, total - valid


def compare(region, before, after, counties, layers, margin=4200):
    """Zwróć dwa pomiary i różnicę po minus przed. Margines wg planu D67."""
    if not math.isfinite(margin) or margin < 0:
        raise ValueError("Niepoprawny margines")
    rows = []
    for phase, bounds in (("przed", before), ("po", after)):
        west, south, east, north = bounds
        if not all(map(math.isfinite, bounds)) or west >= east or south >= north:
            raise ValueError("Niepoprawny bbox")
        row = dict(region=region, wariant=phase)
        for key, pad in (("powiaty_kafel", 0), ("powiaty_far_field", margin)):
            area = box(west-pad, south-pad, east+pad, north+pad)
            codes = {code for code, geom in counties if geom.intersection(area).area > 0}
            row[key] = " ".join(sorted(codes))
        for name in LAYERS:
            sources = layers.get(name)
            pct, gaps = coverage(bounds, sources) if sources else (None, None)
            row[name + "_proc_bbox"] = pct
            row[name + "_luki_px"] = gaps
        rows.append(row)

    old, new = rows
    delta = dict(region=region, wariant="delta_pp_px")
    for key in ("powiaty_kafel", "powiaty_far_field"):
        a, b = set(old[key].split()), set(new[key].split())
        delta[key] = " ".join(sorted("-" + c for c in a-b) + sorted("+" + c for c in b-a))
    for key in old:
        if key not in delta:
            delta[key] = new[key] - old[key] if old[key] is not None else None
    return [old, new, delta]


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--region", required=True)
    for flag in ("--before", "--after"):
        parser.add_argument(flag, type=float, nargs=4, required=True, metavar=("W", "S", "E", "N"))
    parser.add_argument("--counties", type=Path, required=True)
    parser.add_argument("--margin", type=float, default=4200)
    for name in LAYERS:
        parser.add_argument("--" + name, nargs="+", type=Path)
    args = parser.parse_args(argv)
    features = json.loads(args.counties.read_text(encoding="utf-8-sig"))["features"]
    counties = [(str(f["properties"]["teryt"]), shape(f["geometry"])) for f in features]
    with ExitStack() as stack:
        layers = {name: [stack.enter_context(rasterio.open(p)) for p in getattr(args, name) or []]
                  for name in LAYERS}
        if not any(layers.values()):
            parser.error("Podaj co najmniej jedną warstwę")
        rows = compare(args.region, args.before, args.after, counties, layers, args.margin)
    writer = csv.DictWriter(sys.stdout, fieldnames=rows[0], lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)


if __name__ == "__main__":
    main()
