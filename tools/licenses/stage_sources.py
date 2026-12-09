"""Rebuild the attribution index for D67 stages 1–9 from their checked-in inputs."""

import csv
import json
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PLANS = ROOT / "Data/Plans"
MANIFESTS = ROOT / "Data/SourceManifests"
INDEX = ROOT / "docs/LICENSES-ETAPY.md"
STAGES = range(1, 10)

# Shared inputs and PRG/NMPT supplements outside the cache and county tables.
EXTRA_SOURCES = {
    "osm-geofabrik-podlaskie": STAGES,
    "gugik-prg-powiaty": STAGES,
    "gugik-prg-grajewo-22-23": (3,),
    "gugik-prg-powiaty-s8": (8,),
    "gugik-prg-d67-etap9": (9,),
    "gugik-nmpt-2025-d67-etap6": (6,),
    "gugik-nmpt-wcs-d67-etap6": (6,),
    "gugik-nmpt-wcs-kron86-d67-etap6": (6,),
}


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def county_source_ids(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.reader(stream)
        fields = next(reader, [])
        for field in ("teryt", "paczka", "status"):
            positions = [str(column) for column, name in enumerate(fields, start=1) if name == field]
            if len(positions) > 1:
                raise ValueError(f"{path}:1: duplicate {field!r} header at columns {', '.join(positions)}")
        if "status" not in fields:
            raise ValueError(f"{path}:1: missing 'status' column")

        # Track the start of each record, including after blank or multiline rows.
        next_line = reader.line_num + 1
        for values in reader:
            line = next_line
            next_line = reader.line_num + 1
            if not values:
                continue
            row = dict(zip(fields, values))
            status = row.get("status")
            # The D67 county inventories currently define only LOKALNIE.
            if status != "LOKALNIE":
                raise ValueError(f"{path}:{line}: invalid status {status!r}; expected 'LOKALNIE'")
            yield f'gugik-{row["paczka"]}-{row["teryt"]}'


def availability_source_ids(path, tile):
    availability = read_json(path)
    products = availability.get("products", {})
    datasets = availability.get("datasets", {})
    if not isinstance(datasets, dict):
        raise ValueError(f"{path}: 'datasets' must be a mapping")

    missing = [product for product, records in products.items() if records and product not in datasets]
    if missing:
        keys = ", ".join(f"datasets.{product}" for product in sorted(missing))
        raise ValueError(f"{path}: missing required keys: {keys}")

    for product, source in datasets.items():
        if not isinstance(source, str) or not source.strip():
            raise ValueError(f"{path}: datasets.{product} must name a source manifest")
        source_path = MANIFESTS / f"{source}.json"
        if not source_path.is_file():
            raise ValueError(f"{path}: datasets.{product} references missing source manifest {source_path.name}")
        manifest = read_json(source_path)
        for field, expected in (("product", product), ("region", tile)):
            actual = manifest.get(field)
            if actual != expected:
                raise ValueError(
                    f"{path}: datasets.{product} references {source_path.name} "
                    f"with {field} {actual!r}; expected {expected!r}"
                )
    return datasets.values()


def offline_source_pins(tile):
    region = ROOT / "Data/Regions" / tile
    for product, filename in (("nmt", "terrain.json"), ("orto", "ortho.json")):
        metadata = region / filename
        # Match the identifiers emitted by worldgen/wave_inputs.py.
        source = f"wave-offline-{product}-{tile}"
        if metadata.is_file() and read_json(metadata).get("source_manifest") == source:
            yield source


def stage_sources():
    stages_by_id = defaultdict(set)
    for source, stages in EXTRA_SOURCES.items():
        stages_by_id[source].update(stages)
    for stage in STAGES:
        plan = PLANS / f"d67-etap{stage}"
        ids = {row["manifest"] for row in read_csv(plan / "cache.csv")}
        ids.update(county_source_ids(plan / "paczki-powiatowe.csv"))
        for row in read_csv(plan / "queue.csv"):
            tile = row["tile"]
            availability = MANIFESTS / f"{tile}.gugik-availability.json"
            if availability.is_file():
                ids.update(availability_source_ids(availability, tile))
            else:
                pins = ", ".join(offline_source_pins(tile))
                if pins:
                    raise ValueError(
                        f"{availability}: stage {stage}, tile {tile}: missing availability for offline sources {pins}"
                    )
        for source in ids:
            stages_by_id[source].add(stage)
    return dict(sorted(stages_by_id.items()))


def render_index(stages_by_id):
    lines = [
        "# Dane i atrybucje etapów D67 1–9",
        "",
        "Rejestr odtwarzany poleceniem `uv run --no-project python tools/licenses/stage_sources.py`.",
        "Łączy wpisy cache, lokalne paczki powiatowe, manifesty przypięte do kafli offline oraz źródła wspólne i uzupełniające.",
        "Numery etapów oznaczają zakres planowania i przygotowania danych. Skład builda #12 określa [plan builda](owner/BUILD-12.md).",
        "Każdy manifest wskazuje warunki źródła i metadane plików. Godła arkuszy, adresy, daty i SHA-256 są dostępne w podlinkowanych manifestach i tabelach planów.",
        "",
        "| Etap | Arkusze według kafla | Pliki przypięte w cache | Paczki według powiatu |",
        "|---:|---|---|---|",
    ]
    for stage in STAGES:
        plan = f"../Data/Plans/d67-etap{stage}"
        links = " | ".join(f"[{name}]({plan}/{name}.csv)" for name in ("arkusze", "cache", "paczki-powiatowe"))
        lines.append(f"| {stage} | {links} |")
    lines.extend(["", "| Manifest | Etapy | Produkt | Atrybucja |", "|---|---|---|---|"])
    for source, stages in stages_by_id.items():
        manifest = read_json(MANIFESTS / f"{source}.json")
        product = manifest.get("product", "OpenStreetMap" if source == "osm-geofabrik-podlaskie" else "")
        attribution = manifest["attribution"]
        if manifest["id"] != source or not (product and attribution.strip() and manifest["license"].strip()):
            raise ValueError(f"{source}: incomplete source attribution")
        stage_list = ", ".join(map(str, sorted(stages)))
        link = f"[`{source}`](../Data/SourceManifests/{source}.json)"
        lines.append(f"| {link} | {stage_list} | {product} | {attribution} |")
    return "\n".join(lines) + "\n"


if __name__ == "__main__":
    try:
        index = render_index(stage_sources())
    except ValueError as error:
        raise SystemExit(str(error)) from None
    INDEX.write_text(index, encoding="utf-8", newline="\n")
