"""Check both new corridors and the existing passage through Fasty, then author the links."""
import argparse
from pathlib import Path
import tempfile

import yaml

from tools.worldgen.sources import atomic_output
from tools.worldgen.streaming import route_links
from tools.worldgen.streaming.tile_graph import PORTAL_TOL_M
from tools.worldgen.wave_corridors import audit


def merge(source, proposal):
    current = yaml.safe_load(source)
    if current["schema"] != proposal["schema"]:
        raise ValueError("Niezgodne schematy route_links")
    for section in ("links", "corridors"):
        present = {row["id"]: row for row in current[section]}
        for row in proposal[section]:
            if row["id"] in present and present[row["id"]] != row:
                raise ValueError(f"{row['id']}: wpis już istnieje i jest inny")
    new_links, new_corridors = (
        [row for row in proposal[key] if row["id"] not in {old["id"] for old in current[key]}]
        for key in ("links", "corridors")
    )
    if new_links:
        offset = source.index("\ncorridors:")
        generated = yaml.safe_dump(new_links, allow_unicode=True, sort_keys=False)
        tail = source[offset + 1:]
        source = source[:offset + 1] + "  # Fala 25 — S8 / S19 / DK65\n"
        source += "".join("  " + line for line in generated.splitlines(keepends=True)) + tail
    if new_corridors:
        generated = yaml.safe_dump(new_corridors, allow_unicode=True, sort_keys=False)
        source = source.rstrip() + "\n" + "".join("  " + line for line in generated.splitlines(keepends=True))
    return source


def audit_fasty(data):
    legacy = next(c for c in data["corridors"] if c["id"] == "bialystok-tykocin")
    joins = {(j["from"], j["to"]): j for j in legacy["joins"]}
    fasty = ("dk65-04", "dk65-05", "dk65-06", "dk65-07")
    for a, b in zip(fasty, fasty[1:]):
        gate = joins.get((a, b))
        if not gate or len(gate["side"]) != 1 or gate["gapM"] > PORTAL_TOL_M:
            raise ValueError(f"Regresja przejazdu przez Fasty: {a} → {b}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    base = route_links.SRC
    plan = Path(__file__).resolve().parents[2] / "Data/Plans/d67-etap7"
    proposal = yaml.safe_load((plan / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    candidate = merge(base.read_text(encoding="utf-8"), proposal)
    with tempfile.TemporaryDirectory() as work:
        source = Path(work) / "route_links.yaml"
        source.write_text(candidate, encoding="utf-8")
        data = route_links.build(source)
    audit(7, data)
    audit_fasty(data)
    if args.apply:
        with atomic_output(base) as tmp:
            tmp.write_text(candidate, encoding="utf-8", newline="\n")
    print("Etap 7: oba kierunki i szwy dawnej DK65 zgodne.")


if __name__ == "__main__":
    main()
