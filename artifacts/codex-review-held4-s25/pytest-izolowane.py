import io
import subprocess
import sys
import tarfile
from pathlib import Path
from tempfile import TemporaryDirectory

artifacts = Path("artifacts/codex-review-held4-s25").resolve()
targets = {
    194: ("tests/gis/test_wave_preflight.py", "anchor_accepts or anchor_rejects"),
    195: ("tests/gis/test_bdot_zip_cache.py", None),
    196: ("tests/gis/test_ortho_cache.py", None),
    197: ("tests/gis/test_wave_offline.py", "regional_inputs_valid_selection or regional_inputs_rejects_unknown_selection"),
    198: ("tests/gis/test_wave_offline.py", "rejects_mixed_metadata"),
    199: ("tests/gis/test_wave_preflight.py", "inputs_overlap"),
    201: ("tools/worldgen/tests/test_determinism_0173.py tools/worldgen/tests/test_perf_0281.py tools/worldgen/tests/test_profile_build_world.py", None),
    206: ("tests/gis/test_osm_extract_cache.py", None),
    183: ("tests/weather/test_b183.py", None),
    180: ("tests/blender/test_cab_export.py", None),
}
failed = []
for number, (paths, pattern) in targets.items():
    print(f"=== B-{number}", flush=True)
    with TemporaryDirectory(dir=artifacts) as tmp:
        tmp = Path(tmp)
        tracked = ["tools/worldgen"] if number != 183 else ["tests/weather"]
        tracked += sorted({p for p in paths.split() if p.startswith("tests/gis/")})
        if number in (197, 198):
            tracked += ["Data/Plans/d67-etap1", "Data/SourceManifests"]
        if number == 201:
            tracked += ["art-source/world/landmarks/lod_policy.json"]
        if number == 180:
            tracked = [paths, "art-source/truck/interior/export/cab_interior_manifest.json",
                       "tools/blender/truck/interior/check_export.py"]
        tar = subprocess.check_output(["git", "archive", f"codex-b{number}-s25", "--", *tracked])
        with tarfile.open(fileobj=io.BytesIO(tar)) as archive:
            archive.extractall(tmp, filter="data")
        bootstrap = "import sys; root=sys.argv.pop(1); sys.path[:0]=[root, root+'/tools/worldgen']; import pytest; raise SystemExit(pytest.main(sys.argv[1:]))"
        args = [sys.executable, "-B", "-c", bootstrap, str(tmp), "-q", "-p", "no:cacheprovider",
                "--basetemp", str(tmp / "scratch"), *[str(tmp / p) for p in paths.split()]]
        if pattern:
            args += ["-k", pattern]
        result = subprocess.run(args)
        if result.returncode:
            failed.append(number)
print(f"Failed branches: {failed}")
raise SystemExit(bool(failed))
