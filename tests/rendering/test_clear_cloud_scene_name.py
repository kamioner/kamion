"""Offline contract: photographic clear clouds must not marshal Scene.name every frame.

WorldAtmosphere.Push runs from EnvironmentLighting.OnBeginRendering before every frame.
LP_Clear has clearCloudCover 1, so the photo-cloud branch is live on the clear lighting path
(lab default, lighting=clear, visual QA clear). Unity Scene.name allocates a new string.
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ATMO = ROOT / "game/Assets/_Project/Rendering/Runtime/Sky/WorldAtmosphere.cs"
ENV = ROOT / "game/Assets/_Project/Rendering/Runtime/Sky/EnvironmentLighting.cs"


def _push_body(source: str) -> str:
    start = source.index("public static void Push(")
    end = source.index("public static class PhotographicClouds", start)
    return source[start:end]


def canonical_scene_name(name: str) -> str:
    """Mirror of PhotographicClouds.CanonicalSceneName (ADR 0332)."""
    if not name:
        return ""
    if name.endswith("_Tile"):
        name = name[: -len("_Tile")]
    if name.endswith("_High"):
        name = name[: -len("_High")]
    elif name.endswith("_Low"):
        name = name[: -len("_Low")]
    return name


def test_push_does_not_marshal_scene_name():
    push = _push_body(ATMO.read_text(encoding="utf-8"))
    assert "scene.name" not in push
    assert "env.CloudVariantSceneName" in push
    assert "ResolveVariant(CloudSeed, env.CloudVariantSceneName," in push


def test_environment_caches_canonical_scene_name_by_handle():
    env = ENV.read_text(encoding="utf-8")
    assert "internal string CloudVariantSceneName" in env
    getter = env.split("internal string CloudVariantSceneName", 1)[1].split("Cubemap m_Reflection", 1)[0]
    assert "scene.handle" in getter
    assert "scene.name" in getter
    assert "PhotographicClouds.CanonicalSceneName" in getter
    # The marshal stays inside the cache miss, not on the per-frame Push path.
    assert getter.count("scene.name") == 1


def test_canonical_scene_name_strips_tile_and_content_suffix():
    atmosphere = ATMO.read_text(encoding="utf-8")
    assert "internal static string CanonicalSceneName(string name)" in atmosphere
    assert canonical_scene_name("World_knyszyn-w_High") == "World_knyszyn-w"
    assert canonical_scene_name("World_knyszyn-w_Low") == "World_knyszyn-w"
    assert canonical_scene_name("World_knyszyn-w_Tile") == "World_knyszyn-w"
    assert canonical_scene_name("DrivingLab") == "DrivingLab"
    assert canonical_scene_name("") == ""


def test_clear_preset_enables_photo_clouds_other_shipped_presets_do_not():
    lighting = ROOT / "game/Assets/_Project/Rendering/Settings/Lighting"
    clear = (lighting / "LP_Clear.asset").read_text(encoding="utf-8")
    assert "clearCloudCover: 1" in clear
    for name in ("LP_Overcast.asset", "LP_LowSun.asset", "LP_Dusk.asset", "LP_Night.asset"):
        text = (lighting / name).read_text(encoding="utf-8")
        assert "clearCloudCover: 0" in text, name
