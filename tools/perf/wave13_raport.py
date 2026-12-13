"""Raport prób VehicleLabTests z pliku NUnit XML wygenerowanego przez Unity."""

import argparse
from pathlib import Path
import xml.etree.ElementTree as ET

FIXTURE = "Game.Tests.VehicleLabTests"
SKIPPED = {"Skipped", "Ignored", "Explicit", "NotRunnable"}


def cases(node, assembly, fixture=None):
    if node.tag == "test-suite":
        if node.get("type") == "Assembly":
            assembly = node.get("name", assembly)
        if node.get("type") == "TestFixture" or not node.get("type"):
            fixture = node.get("fullname") or node.get("name")
    elif node.tag == "test-case":
        fullname = node.get("fullname", "")
        owner = node.get("classname") or fullname.partition("(")[0].rpartition(".")[0] or fixture
        if owner in (FIXTURE, "VehicleLabTests"):
            yield assembly, node.get("name") or fullname, node.get("result")
        return
    for child in node:
        yield from cases(child, assembly, fixture)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("xml", type=Path)
    path = parser.parse_args(argv).xml
    try:
        root = ET.parse(path).getroot()
    except (OSError, ET.ParseError) as error:
        parser.error(str(error))

    executed = skipped = 0
    unsuccessful = False
    for assembly, name, status in cases(root, root.get("name", path.stem)):
        print(f"{assembly} {FIXTURE} {name} {status or 'Brak statusu'}")
        if status in SKIPPED:
            skipped += 1
        elif status in {"Passed", "Failed", "Inconclusive", "Warning"}:
            executed += 1
            unsuccessful |= status != "Passed"
        else:
            print(f"Brak wyniku dla {name} z rozpoznanym statusem NUnit")
            return 2

    if not executed and not skipped:
        print(f"Brak wyniku dla {FIXTURE}")
        return 2
    print(f"{FIXTURE} wykonane={executed} pominięte={skipped}")
    return int(not executed or unsuccessful)


if __name__ == "__main__":
    raise SystemExit(main())
