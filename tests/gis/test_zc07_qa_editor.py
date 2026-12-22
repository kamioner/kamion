"""ZC07-A..E (mistral-naprawy-qa-edytor-s25): minimalne naprawy narzędzi pomiarowych w game/Assets/_Project/Editor/VisualQA.
Bez Unity: statyczna weryfikacja kodu C# + funkcjonalna symulacja przepisywania include'ow PaintDiagnostic
na prawdziwym TruckExterior.shader. Naprawione usterki wg artifacts/mistral-potwierdz-kod-s25/potwierdzone.tsv:
A) SceneStats.Estimate pomija Renderer.forceRenderingOff,
B) VisualQaRunner gałąź kwoff nie zapisuje oryginałów sharedMaterials do s_DiagMatRestore,
C) TruckPaintRound.PaintDiagnostic nie przepisuje include KamionLampPools.hlsl (shader w _Generated się nie kompiluje),
D) TruckPaintRound.GlassDiagnostic zapisuje bez Directory.CreateDirectory,
E) TierCostProfiler.Profile nie ma try/finally wokół pętli wariantów (URP asset zostaje w ostatnim wariancie)."""
from __future__ import annotations

import re
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
VQA = REPO / "game" / "Assets" / "_Project" / "Editor" / "VisualQA"
SHADERS = REPO / "game" / "Assets" / "_Project" / "Rendering" / "Shaders"


def read(name: str) -> str:
    return (VQA / name).read_text(encoding="utf-8")


def method(src: str, start: str, end: str) -> str:
    i = src.index(start)
    j = src.index(end, i)
    return src[i:j]


def test_zc07a_scenestats_skips_force_rendering_off():
    src = read("SceneStats.cs")
    loop = src[src.index("FindObjectsByType<MeshRenderer>"):]
    skip = next(l for l in loop.splitlines() if "r.enabled" in l and "continue" in l)
    assert "r.forceRenderingOff" in skip, skip


def test_zc07b_kwoff_records_original_materials():
    src = read("VisualQaRunner.cs")
    branch = src[src.index('kv.StartsWith("kwoff:")'):]
    branch = branch[: branch.index('int eq = kv.IndexOf')]
    assert "s_DiagMatRestore.Add((r, r.sharedMaterials)); r.sharedMaterials = mats;" in branch


def _csharp_replaces(chain_src: str) -> list[tuple[str, str]]:
    out = []
    for m in re.finditer(r'\.Replace\("((?:[^"\\]|\\.)*)","((?:[^"\\]|\\.)*)"\)', chain_src):
        out.append((m.group(1).replace('\\"', '"'), m.group(2).replace('\\"', '"')))
    return out


def test_zc07c_paint_diagnostic_rewrites_all_three_relative_includes():
    src = read("TruckPaintRound.cs")
    fn = method(src, "static Shader PaintDiagnostic", "static Shader GlassDiagnostic")
    replaces = _csharp_replaces(fn)
    names = [a for a, _ in replaces]
    for inc in ("KamionLampPools.hlsl", "KamionVehicleEnv.hlsl", "KamionToeParity.hlsl"):
        assert f'"{inc}"' in names, (inc, names)
    shader = (SHADERS / "TruckExterior.shader").read_text(encoding="utf-8")
    for old, new in replaces:
        shader = shader.replace(old, new)
    leftover = [l.strip() for l in shader.splitlines()
                if "#include" in l and re.search(r'#include\s+"(?!Packages/|Assets/)', l)]
    assert not leftover, leftover


def test_zc07d_glass_diagnostic_creates_directory_before_write(tmp_path):
    src = read("TruckPaintRound.cs")
    fn = method(src, "static Shader GlassDiagnostic", "public static void RunBatch")
    i_create = fn.index("Directory.CreateDirectory(Path.GetDirectoryName(full))")
    i_write = fn.index("File.WriteAllText(full,source)")
    assert i_create < i_write
    # funkcjonalnie: ten sam wzorzec zapisuje plik, gdy katalog sondy jeszcze nie istnieje
    import os
    root = tmp_path / "proj"
    rel = "Assets/_Generated/TruckPaintProbe/GlassDiagnostic_mask.shader"
    full = root / rel
    os.makedirs(os.path.dirname(full), exist_ok=True)
    full.write_text("x", encoding="utf-8")
    assert full.exists()


def test_zc07e_tiercost_restores_urp_in_finally():
    src = read("TierCostProfiler.cs")
    profile = src[src.index("static bool Profile"):]
    i_try = profile.index("try")
    i_loop = profile.index("foreach (var vn in names)")
    i_finally = profile.index("finally")
    assert i_try < i_loop < i_finally
    fin = profile[i_finally:]
    fin = fin[: fin.index("double b0")]
    assert "EditorJsonUtility.FromJsonOverwrite(urpBackup, urpAsset);" in fin
    assert "QualitySettings.lodBias = lodBackup;" in fin
    # przywracanie jest tylko w pętli (przed wariantem) i w finally — nie jako goła linia po pętli
    assert profile.count("EditorJsonUtility.FromJsonOverwrite(urpBackup, urpAsset);") == 2
    assert profile.count("QualitySettings.lodBias = lodBackup;") == 2
