r"""Testy logiki napraw GR-Q..GR-V skryptów eksportu ciężarówki
(artifacts/mistral-potwierdz-mapa-s25/potwierdzone.tsv, grupy GR-Q do GR-V).

Bez Blendera i Unity: naprawiona logika mieszka w module bez `import bpy`
(tools/blender/truck/export_qa.py) oraz w samych skryptach QA (ao_preview.py, ao_cloth_block.py),
które Blender-skrypty tylko wywołują. Testy podłączeń (wiring) sprawdzają źródła skryptów bpy.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/blender/test_naprawy_eksport_truck_s25.py
"""
import importlib.util
import json
import sys
from pathlib import Path

import numpy as np
import pytest
from PIL import Image

REPO = Path(__file__).resolve().parents[2]
TRUCK = REPO / "tools" / "blender" / "truck"


def load(name, rel):
    spec = importlib.util.spec_from_file_location(name, TRUCK / rel)
    m = importlib.util.module_from_spec(spec)
    sys.modules[name] = m
    spec.loader.exec_module(m)
    return m


EQ = load("export_qa", "export_qa.py")
AOP = load("ao_preview_s25", Path("interior") / "ao_preview.py")
AOC = load("ao_cloth_block_s25", Path("interior") / "ao_cloth_block.py")


class FakeObj:
    def __init__(self, name):
        self.name = name


# ------------------------------------------------------------------ GR-Q
def test_gr_q_picks_windows_not_cluster_cover():
    objs = [FakeObj("CAB_Glass_LOD2"), FakeObj("CAB_Glass_Windows_LOD2"), FakeObj("CAB_ShellPlaceholder_LOD2")]
    assert EQ.pick_interior_glass(objs).name == "CAB_Glass_Windows_LOD2"


def test_gr_q_missing_windows_glass_exits_nonzero():
    with pytest.raises(SystemExit) as e:
        EQ.pick_interior_glass([FakeObj("CAB_Glass_LOD2"), FakeObj("CAB_Interior_LOD2")])
    assert e.value.code != 0


def test_gr_q_requires_glass_samples():
    with pytest.raises(SystemExit) as e:
        EQ.require_glass_samples({"interior_windscreen_behind_exterior_m": {"samples": 0}})
    assert e.value.code != 0
    assert EQ.require_glass_samples({"interior_windscreen_behind_exterior_m": {"samples": 37}}) == 37
    with pytest.raises(SystemExit):
        EQ.require_glass_samples({})


# ------------------------------------------------------------------ GR-R
def _save_atlas(path, size, value=200):
    Image.fromarray(np.full((size, size), value, np.uint8), "L").save(path)


def test_gr_r_coverage_resolution_comes_from_atlas(tmp_path):
    atlas = tmp_path / "T_Cab_AO_LOD0.png"
    _save_atlas(atlas, 64)
    ao = np.asarray(Image.open(atlas).convert("L"), float)
    cov_dir = tmp_path / "cov"
    cov_dir.mkdir()
    np.save(cov_dir / "ao_coverage_64.npy", np.ones((64, 64), np.uint8))
    cov = AOP.load_coverage(str(cov_dir), ao.shape)
    assert cov.shape == (64, 64) and cov.all()


def test_gr_r_aborts_on_shape_mismatch(tmp_path):
    cov_dir = tmp_path / "cov"
    cov_dir.mkdir()
    np.save(cov_dir / "ao_coverage_64.npy", np.ones((32, 32), np.uint8))   # stara maska 2048-era
    with pytest.raises(SystemExit) as e:
        AOP.load_coverage(str(cov_dir), (64, 64))
    assert e.value.code != 0


def test_gr_r_aborts_on_missing_mask_for_atlas_resolution(tmp_path):
    cov_dir = tmp_path / "cov"
    cov_dir.mkdir()
    np.save(cov_dir / "ao_coverage_2048.npy", np.ones((2048, 2048), np.uint8))   # to stare 2048 nie wystarczy
    with pytest.raises(SystemExit) as e:
        AOP.load_coverage(str(cov_dir), (4096, 4096))
    assert e.value.code != 0


def test_gr_r_no_fixed_2048_left_in_source():
    src = (TRUCK / "interior" / "ao_preview.py").read_text(encoding="utf-8")
    assert "ao_coverage_2048" not in src
    assert "load_coverage" in src


# ------------------------------------------------------------------ GR-S
def test_gr_s_bumper_front_is_measured_max_y():
    pts = [type("P", (), {"y": v})() for v in (1.30, 1.417, 1.20)]
    assert EQ.front_y_max(pts) == pytest.approx(1.417)


def test_gr_s_empty_lower_group_is_an_error():
    with pytest.raises(ValueError):
        EQ.front_y_max([])


# ------------------------------------------------------------------ GR-T
class FakeMats(list):
    """Blender 4.x: Mesh.materials.clear() zeruje material_index ścian (GR-T)."""

    def __init__(self, mesh, items):
        super().__init__(items)
        self._mesh = mesh

    def clear(self):
        super().clear()
        for p in self._mesh.polygons:
            p.material_index = 0


class FakePoly:
    def __init__(self, i):
        self.material_index = i


class FakeMesh:
    def __init__(self, n_faces, n_slots):
        self.polygons = [FakePoly(i % n_slots) for i in range(n_faces)]
        self.materials = FakeMats(self, [f"old{i}" for i in range(n_slots)])


def test_gr_t_swap_preserves_face_indices():
    mesh = FakeMesh(6, 3)
    EQ.swap_materials(mesh, ["clayA", "clayB", "clayC"])
    assert list(mesh.materials) == ["clayA", "clayB", "clayC"]
    assert [p.material_index for p in mesh.polygons] == [0, 1, 2, 0, 1, 2]


def test_gr_t_swap_clamps_indices_when_slots_shrink():
    mesh = FakeMesh(4, 3)          # obiekt GLASS_*/MIRROR_*: 3 stare sloty -> 1 glinka
    EQ.swap_materials(mesh, ["glass"])
    assert list(mesh.materials) == ["glass"]
    assert all(p.material_index == 0 for p in mesh.polygons)


# ------------------------------------------------------------------ GR-V
def test_gr_v_keep_flag_collects_own_maps(tmp_path):
    tex = tmp_path / "textures" / "High"
    tex.mkdir(parents=True)
    (tex / "T_Cab_Leather_C.png").write_bytes(b"leather-bytes")
    (tex / "T_Cab_Plastic_C.png").write_bytes(b"plastic-bytes")
    kept = EQ.collect_keep_maps(str(tmp_path), "--keep-leather-maps", "T_Cab_Leather_*.png")
    assert list(kept.values()) == [b"leather-bytes"]


def test_gr_v_keep_flag_fails_with_its_own_name(tmp_path):
    tex = tmp_path / "textures" / "Low"
    tex.mkdir(parents=True)
    (tex / "T_Cab_Plastic_C.png").write_bytes(b"x")     # tylko plastiki, a flaga skórzana -> błąd
    with pytest.raises(FileNotFoundError) as e:
        EQ.collect_keep_maps(str(tmp_path), "--keep-leather-maps", "T_Cab_Leather_*.png")
    assert "--keep-leather-maps" in str(e.value)
    kept = EQ.collect_keep_maps(str(tmp_path), "--keep-plastic-maps", "T_Cab_Plastic_*.png")
    assert len(kept) == 1


def test_gr_v_empty_dir_fails_with_flag_name(tmp_path):
    with pytest.raises(FileNotFoundError) as e:
        EQ.collect_keep_maps(str(tmp_path), "--keep-plastic-maps", "T_Cab_Plastic_*.png")
    assert "--keep-plastic-maps" in str(e.value)


# ------------------------------------------------------------------ GR-U
def _make_tex_dir(tmp_path, lods):
    """lods: {lod: rozdzielczość High}; tiery Medium/Low = połowa, jak w eksporcie."""
    tex = tmp_path / "textures"
    for lod, s in lods.items():
        for tier, scale in (("High", 1), ("Medium", 2), ("Low", 4)):
            d = tex / tier
            d.mkdir(parents=True, exist_ok=True)
            s_t = s // scale
            arr = np.full((s_t, s_t), 200, np.uint8)
            r0, r1, c0 = AOC.block(s, s_t)
            arr[r0:r1, c0:] = 0          # stary blok materialny — ma zostać nadpisany
            Image.fromarray(arr, "L").save(d / f"T_Cab_AO_LOD{lod}.png")
    return tex


def test_gr_u_all_lods_written_exit_0_and_block_rewritten(tmp_path, monkeypatch, capsys):
    monkeypatch.setattr(AOC, "AO_RES", {0: 64, 1: 32, 2: 16})
    tex = _make_tex_dir(tmp_path, {0: 64, 1: 32, 2: 16})
    cov = tmp_path / "cov"
    cov.mkdir()
    for r in (64, 32, 16):
        np.save(cov / f"ao_coverage_{r}.npy", np.ones((r, r), np.uint8))
    rc = AOC.main(tex, cov)
    out = json.loads(capsys.readouterr().out.strip().splitlines()[-1])
    assert rc == 0
    assert set(out) == {"LOD0", "LOD1", "LOD2"}
    hi = np.asarray(Image.open(tex / "High" / "T_Cab_AO_LOD0.png").convert("L"))
    r0, r1, c0 = AOC.block(64, 64)
    assert (hi[r0:r1, c0:] == 200).all()     # cloth block = średnia z coverage (200/255 -> 200)


def test_gr_u_skipped_lod_exits_nonzero(tmp_path, monkeypatch, capsys):
    monkeypatch.setattr(AOC, "AO_RES", {0: 64, 1: 32})
    tex = _make_tex_dir(tmp_path, {0: 64, 1: 32})
    cov = tmp_path / "cov"
    cov.mkdir()
    np.save(cov / "ao_coverage_64.npy", np.ones((64, 64), np.uint8))   # brak maski LOD1
    assert AOC.main(tex, cov) == 1
    captured = capsys.readouterr()
    assert "LOD1: skipped" in captured.out
    assert "FAIL" in captured.err


def test_gr_u_no_block_written_exits_nonzero(tmp_path, monkeypatch):
    monkeypatch.setattr(AOC, "AO_RES", {0: 64})
    tex = _make_tex_dir(tmp_path, {0: 64})
    cov = tmp_path / "cov"
    cov.mkdir()                          # pusty katalog coverage
    assert AOC.main(tex, cov) == 1


def test_gr_u_main_guard_uses_sys_exit():
    src = (TRUCK / "interior" / "ao_cloth_block.py").read_text(encoding="utf-8")
    assert "sys.exit(main(" in src


# ------------------------------------------------------------------ wiring (źródła skryptów bpy)
def _src(rel):
    return (TRUCK / rel).read_text(encoding="utf-8")


def test_gr_q_wired_in_exterior_a6_export():
    src = _src(Path("exterior") / "a6_export.py")
    assert "EQ.pick_interior_glass(new)" in src
    assert "EQ.require_glass_samples(cmp_)" in src
    assert 'o.name.startswith("CAB_Glass")' not in src


def test_gr_v_wired_in_interior_a6_export():
    src = _src(Path("interior") / "a6_export.py")
    main_src = src.split("def main():", 1)[1]
    assert 'EQ.collect_keep_maps(out, "--keep-leather-maps"' in main_src
    assert 'EQ.collect_keep_maps(out, "--keep-plastic-maps"' in main_src
    assert 'raise FileNotFoundError("--keep-leather-maps' not in src


def test_gr_t_wired_in_fit_render():
    src = _src("fit_render.py")
    assert "materials.clear()" not in src
    assert src.count("EQ.swap_materials(") == 3


def test_gr_s_wired_in_scene():
    src = _src(Path("exterior") / "scene.py")
    assert "bumper_y = 1.522" not in src
    assert "EQ.front_y_max(" in src
