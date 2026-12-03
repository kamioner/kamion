import importlib.machinery
import importlib.util
import subprocess
import sys
import tempfile
from pathlib import Path
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[2]


def load_at(ref, rel):
    path = ROOT / rel
    name = ref.replace("-", "_") + "_" + path.stem.replace("-", "_")
    loader = importlib.machinery.SourceFileLoader(name, str(path))
    mod = importlib.util.module_from_spec(importlib.util.spec_from_loader(name, loader))
    sys.modules[name] = mod
    source = subprocess.check_output(["git", "show", f"{ref}:{rel}"], cwd=ROOT)
    exec(compile(source, str(path), "exec"), mod.__dict__)
    return mod


def wrong_build_log(folder):
    post = load_at("27fdb8adb", "scripts/postbuild-windows.py")
    pkg = load_at("27fdb8adb", "scripts/package-windows.py")
    pkg.postbuild = post
    build = folder / "kamion-0.1.0-4ee3e02626-regions"
    (build / "Kamion_Data").mkdir(parents=True)
    (build / "Kamion_Data" / "globalgamemanagers").write_bytes(b"fixture with Boot only")
    (build / "Kamion.exe").write_bytes(b"MZ fixture")
    (build / "UnityPlayer.dll").write_bytes(b"MZ fixture")
    boot = "Assets/Scenes/Boot.unity"
    scene = "Assets/_Generated/World/knyszyn/World_knyszyn.unity"
    log = folder / "unity.log"
    log.write_text(f"[BUILD] Windows x64 -> {folder / 'another' / 'Kamion.exe'} (development=False) scenes=[{boot}, {scene}]\n",
                   encoding="utf-8")
    assert post.main([str(build), "--log", str(log), "--git-sha", "4ee3e02626"]) == 0
    log.unlink()
    plan = pkg.plan_package(build)
    assert scene in plan.recorded_id["scenePaths"]
    assert Path("Kamion-knyszyn.cmd") in plan.files
    print("B-169: postbuild 0; after deleting wrong log, 1 foreign region launcher selected from recorded scenePaths")
    log.write_text(f"[BUILD] Windows x64 -> {build / 'Kamion.exe'} (development=False) scenes=[{boot}, {scene}]\n",
                   encoding="utf-8")
    assert post.main([str(build), "--log", str(log), "--git-sha", "4ee3e02626"]) == 0
    log.unlink()
    assert post.main([str(build), "--git-sha", "4ee3e02626"]) == 0
    rerun = pkg.plan_package(build)
    assert rerun.content == plan.content
    assert "scenePaths" not in rerun.recorded_id
    assert Path("Kamion-knyszyn.cmd") not in rerun.files
    print("B-169: successful postbuild retry without log drops scenePaths and 1 region launcher with identical content")


def cleanup_failure(folder):
    pkg = load_at("c187e637b", "scripts/package-windows.py")
    folder.mkdir()
    out, stage = folder / "out", folder / "stage"
    out.mkdir()
    stage.mkdir()
    names = ("sample.zip", "sample.zip.sha256", "sample.json")
    for name in names:
        (out / name).write_bytes(b"previous")
        (stage / name).write_bytes(b"new")
    lock = out / ".sample.publish-lock"
    with patch.object(pkg.shutil, "rmtree", side_effect=PermissionError("fixture: backup locked during cleanup")):
        try:
            pkg._publish_package(tuple(stage / name for name in names), out, lock)
        except PermissionError:
            pass
        else:
            raise AssertionError("Expected cleanup error")
    assert all((out / name).read_bytes() == b"new" for name in names)
    assert all((lock / name).read_bytes() == b"previous" for name in names)
    try:
        pkg._publish_package(tuple(stage / name for name in names), out, lock)
    except pkg.PackageError as exc:
        assert "locked" in str(exc)
    else:
        raise AssertionError("Expected blocked retry")
    print("B-171: cleanup error after all 3 output files changed; retries report a live publication lock")


def ortho_fit():
    mod = load_at("c97e019bb", "tools/worldgen/qa/ortho_sidewalks.py")
    outside = 4
    rows = [{"valid": i <= outside, "built_up": i >= outside, "left_m": 5.0 if i < outside else 3.0, "right_m": 3.0}
            for i in range(10)]
    edge = dict(mod.edge_summary(rows, 3.0), osm_way=7, carriageway_m=6.0,
                stations=rows, edge="w7:1-2", width_src="fixture")
    mod.pool_ways([edge])
    overrides = mod.overrides_of({"edges": [edge], "ortho": {"source_manifest": "fixture"}})
    assert overrides[0]["set"]["side_left"] == "sidewalk"
    print(f"B-137: {outside}/10 stations outside the sign zone; all positive evidence is outside; fit emits an unconditional full-edge sidewalk")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
        folder = Path(tmp)
        wrong_build_log(folder)
        cleanup_failure(folder / "publisher")
        ortho_fit()
