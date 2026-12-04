"""Materialize regional indexes from the wave's accepted offline inventory."""
import argparse
import csv
import json
from pathlib import Path

if __package__:
    from .sources import REPO_ROOT, atomic_output, sha256_of
else:
    from sources import REPO_ROOT, atomic_output, sha256_of


REGIONAL_METADATA_FIELDS = ("license", "attribution", "provider", "product")


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def regional_entries(plan, tiles):
    """Select wave entries in plan order, with an empty filter selecting all tiles."""
    entries = rows(plan / "queue.csv")
    updates = plan / "odswiezane.csv"
    if updates.is_file():
        entries += rows(updates)
    known = {entry["tile"] for entry in entries}
    if len(known) != len(entries):
        raise ValueError(f"Powtórzony kafel w kolejce lub aktualizacji: {plan}")
    selected = set(tiles or ())
    unknown = selected - known
    if unknown:
        raise ValueError(f"Nieznane ID kafli: {', '.join(sorted(unknown))}")
    return [entry for entry in entries if not selected or entry["tile"] in selected]


def verify_cache_file(path, record, file_hashes):
    info = path.stat()
    # Metadata can detect some edits within a stage. Start each stage with a fresh cache.
    fingerprint = (info.st_dev, info.st_ino, info.st_size, info.st_mtime_ns, info.st_ctime_ns)
    cached_fingerprint, digest = file_hashes.get(path, (None, None))
    if cached_fingerprint != fingerprint:
        digest = sha256_of(path)
        file_hashes[path] = (fingerprint, digest)
    if digest != record["sha256"] or info.st_size != int(record["size_bytes"]):
        raise ValueError(f"Niezgodny cache: {record['local_path']}")


def regional_inputs(root, plan, write=False, tiles=(), check_indexes=True):
    if __package__:
        from .regions import source_pins
    else:
        from regions import source_pins
    entries = regional_entries(plan, tiles)
    directory = root / "Data/SourceManifests"
    pins = rows(plan / "cache.csv")
    sheets = rows(plan / "arkusze.csv")
    counties = rows(plan / "paczki-powiatowe.csv")
    expected = {}
    file_hashes = {}

    def verify(record):
        verify_cache_file(root / record["local_path"], record, file_hashes)

    for entry in entries:
        tile = entry["tile"]
        products = {}
        datasets = {}
        for product in ("NMT", "ORTO"):
            files = []
            metadata_by_manifest = {}
            for sheet in (s for s in sheets if s["region"] == tile and s["produkt"] == product):
                godlo = sheet["godło_1_5000"]
                chosen = [p for p in pins if p["godlo"] == godlo and
                          p["manifest"].startswith(f"gugik-{product.lower()}-")]
                if len(chosen) != 1 or sheet["status"] != "LOKALNIE":
                    raise ValueError(f"Brak jednoznacznego odbioru: {tile} {product} {godlo}")
                pin = chosen[0]
                source = json.loads((directory / (pin["manifest"] + ".json")).read_text(encoding="utf8"))
                records = [f for f in source["files"] if all(f[k] == pin[k] for k in ("godlo", "local_path", "sha256"))]
                if len(records) != 1:
                    raise ValueError(f"Niezgodny manifest: {pin}")
                nmt_year = source_pins(tile).get("nmt_year") if product == "NMT" else None
                if nmt_year and str(records[0].get("akt_rok")) != str(nmt_year):
                    raise ValueError(f"{tile}: {godlo} nie jest z przypiętego rocznika NMT {nmt_year}")
                verify(records[0])
                files.append(records[0])
                metadata_by_manifest[pin["manifest"]] = {
                    field: source[field] for field in REGIONAL_METADATA_FIELDS
                }
            if not files:
                raise ValueError(f"Brak arkuszy: {tile} {product}")
            metadata = next(iter(metadata_by_manifest.values()))
            conflicts = [
                field for field in REGIONAL_METADATA_FIELDS
                if any(other[field] != metadata[field] for other in metadata_by_manifest.values())
            ]
            if conflicts:
                manifests = ", ".join(sorted(metadata_by_manifest))
                raise ValueError(
                    f"Konflikt metadanych: {tile} {product}, pola: {', '.join(conflicts)}, manifesty: {manifests}"
                )
            ident = f"wave-offline-{product.lower()}-{tile}"
            datasets[product] = ident
            products[product] = files
            expected[ident] = dict(metadata, id=ident, region=tile, files=files)
        packages = [p for p in counties if p["region"] == tile]
        if not packages or any(p["status"] != "LOKALNIE" for p in packages):
            raise ValueError(f"Brak paczek: {tile}")
        for package in packages:
            ident = f"gugik-{package['paczka']}-{package['teryt']}"
            manifest = json.loads((directory / (ident + ".json")).read_text(encoding="utf8"))
            if not manifest["files"]:
                raise ValueError(f"Pusta paczka: {ident}")
            for record in manifest["files"]:
                verify(record)
        expected[tile + ".gugik-availability"] = dict(region=tile, datasets=datasets, products=products)

    for ident, value in expected.items() if check_indexes else ():
        dest = directory / (ident + ".json")
        if dest.exists() and json.loads(dest.read_text(encoding="utf8")) == value:
            continue
        if not write:
            raise ValueError(f"Brak lub niezgodny indeks regionalny: {dest}")
        with atomic_output(dest) as tmp:
            tmp.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf8", newline="\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plan", type=Path)
    parser.add_argument("--write", action="store_true")
    parser.add_argument("--tiles", nargs="+", default=[])
    args = parser.parse_args()
    regional_inputs(REPO_ROOT, args.plan, args.write, args.tiles)
