"""Run selected offline branch tests and two clean source integrations."""
import io
from pathlib import Path
import runpy
import subprocess
import sys
import tarfile
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
helpers = runpy.run_path(str(HERE / "sprawdz-integracje.py"))
git, put, read = (helpers[name] for name in ("git", "put", "read"))


WORLD = "tools/worldgen"
STREET = f"{WORLD}/streetscape"
GIS = "tests/gis"
CHM = "test_forest_chm_0339.py"
RAIL = "test_rail_0217.py"
WATER = "test_water_0213.py"
PROBE = r"""
import shapely
from shapely.geometry import mapping
from streetscape import water

def water_surfaces():
    lake = shapely.box(0, 0, 6, 6)
    outlet = shapely.box(6, 1, 16, 5)
    src = {"bdot10k": {"OT_PTWP_A": [
        {"id": "lake", "props": {"rodzaj": "woda stojąca"}, "geometry": mapping(lake)}
    ]}, "osm": {"lines": [], "areas": [
        {"osm_id": 1, "osm_type": "way", "part": 0, "tags": {"water": "river"},
         "geometry": mapping(outlet)}
    ]}}
    for banks in (False, True):
        flow, still, _, _ = water.water_outlines(src, (0, 0), for_banks=banks)
        print(f"B-262 for_banks={banks}: flow={sum(p.area for p in flow):g} m2; "
              f"still={sum(p.area for p in still):g} m2")
"""

BOOT = """import sys
root = sys.argv.pop(1)
sys.path[:0] = [root, root + '/tools/worldgen', root + '/tests/gis']
import pytest
raise SystemExit(pytest.main(sys.argv[1:]))
"""


def archive(tmp, ref, paths):
    with tarfile.open(fileobj=io.BytesIO(git("archive", ref, "--", *paths))) as stream:
        stream.extractall(tmp, filter="data")


def integrate(tmp, base, left, right, path):
    for name, ref in zip(("left", "base", "right"), (left, base, right)):
        put(tmp / name, read(ref, path))
    result = subprocess.check_output(["git", "merge-file", "-p", "left", "base", "right"], cwd=tmp)
    put(tmp / path, result)


def run(refs, number, tests, pattern=None, *, extra=(), partner=None, common=()):
    ref, base = refs[number]
    with TemporaryDirectory(dir=HERE) as name:
        tmp = Path(name)
        target = [f"{GIS}/{p}" for p in tests]
        initial = [p for p in target if subprocess.run(
            ["git", "cat-file", "-e", f"{ref}:{p}"], capture_output=True).returncode == 0]
        archive(tmp, ref, [WORLD, *initial, *extra])
        put(tmp / f"{GIS}/conftest.py", b"from pathlib import Path\nREPO = Path(__file__).resolve().parents[2]\n")
        if partner:
            partner_ref, _ = refs[partner]
            for path in set(target) - set(initial):
                put(tmp / path, read(partner_ref, path))
            for path in common:
                integrate(tmp, base, ref, partner_ref, path)
        if number == "b261":
            # Geometry comparison uses the same source object for the two consumers.
            put(tmp / f"{GIS}/water_probe.py", (PROBE + "\nwater_surfaces()\n").encode())
            command = "import sys; sys.path[:0]=sys.argv[1:3]; import water_probe"
            subprocess.run([sys.executable, "-B", "-c", command, str(tmp / WORLD), str(tmp / GIS)],
                           check=True)
            archive(tmp, partner_ref, [f"{STREET}/water_banks.py"])
        label = f"{number} {partner}" if partner else number
        print(f"=== {label}", flush=True)
        args = ["-q", "-p", "no:cacheprovider", "--basetemp", str(tmp / "scratch")]
        if pattern:
            args += ["-k", pattern]
        result = subprocess.run([sys.executable, "-B", "-c", BOOT, str(tmp), *args,
                                 *[str(tmp / p) for p in target]])
        return result.returncode


def pc_metrics(ref):
    with TemporaryDirectory(dir=HERE) as name:
        root = Path(name)
        catalog = "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
        suite = "tools/pcperf/tests/test_pc_metrics.py"
        archive(root, ref, ["tools/pcperf", catalog])
        print("=== b251", flush=True)
        result = subprocess.run([sys.executable, "-B", "-m", "pytest", "-q", "-p", "no:cacheprovider",
                                 "--basetemp", str(root / "scratch"), suite, "-k",
                                 "scene or transition or unknown_index"], cwd=root)
        return result.returncode


if __name__ == "__main__":
    refs = {branch.split("-")[1]: (ref, base)
            for branch, ref, base in (line.split() for line in (HERE / "refs.txt").read_text().splitlines()[2:])}
    checks = [
        ("b239", ["test_priority_b239.py"], None, {}),
        ("b241", ["test_directional_speed_b241.py"], None, {}),
        ("b243", ["test_p8_krtg_0243.py"], None, {}),
        ("b256", [CHM], "reduce_and_gaps or missing_samples or partial_cell_cover",
         {"extra": [f"{GIS}/test_house_greenery_0163.py", "art-source/world/vegetation"]}),
        ("b257", [CHM], "mask or gaps", {
            "extra": [f"{GIS}/test_house_greenery_0163.py"], "partner": "b258",
            "common": [f"{STREET}/forest_chm.py", f"{GIS}/{CHM}"],
        }),
        ("b259", ["test_terrain_edge_lighting_b259.py"], None, {}),
        ("b260", ["test_terrain_seam_b260.py"], None, {}),
        ("b261", [WATER, "test_water_b262.py"],
         "seam_levels or wet_corner or linear_correction or partial_coverage or competing_bank or "
         "parallel_axis or touching_branch or parallel_route", {
             "extra": [f"{GIS}/test_water_0210.py"], "partner": "b262",
             "common": [f"{STREET}/water.py"],
         }),
        ("b264", ["test_beam_bridge_dw678.py"], "bridge_frame", {
            "extra": ["Data/Regions/dw678-09/overrides.yaml"],
        }),
        ("b266", [RAIL], "tile_clip", {}),
        ("b267", [RAIL], "two_ways or grade_separated or skew_crossing", {}),
    ]
    failed = []
    for number, paths, pattern, options in checks:
        if run(refs, number, paths, pattern, **options):
            failed.append(number)
    if pc_metrics(refs["b251"][0]):
        failed.append("b251")
    print("Failed suites:", failed)
    raise SystemExit(bool(failed))
