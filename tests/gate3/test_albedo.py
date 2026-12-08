"""Gate 3 CLI coverage for declared albedo textures and flat colours."""
import json
from pathlib import Path
import subprocess
import sys

from PIL import Image
import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/gate3_evidence.py"
BASE_MAP = "Assets/qa_albedo.png"
SOURCE_SIZE = 1024
SOURCE_CASES = {"clustered", "scattered", "alpha-127", "alpha-128"}


@pytest.fixture
def editor_renders(tmp_path):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light in ("clear", "overcast"):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray" if light == "clear" else "silver").save(render)


def run_evidence(repo):
    return subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(repo), "--out", str(repo),
         "--phone-dir", str(repo / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )


@pytest.mark.parametrize(
    "case, code, measured, range_failures, reason",
    [
        ("in-range", 0, 2, 0, None),
        ("out-of-range", 1, 2, 1, None),
        ("clustered", 1, 2, 1, None),
        ("scattered", 1, 2, 1, None),
        ("alpha-127", 0, 2, 0, None),
        ("alpha-128", 1, 2, 1, None),
        ("missing", 1, 1, 0, "missing"),
        ("invalid-image", 1, 1, 0, "unreadable"),
        ("directory", 1, 1, 0, "unreadable"),
        ("flat-colour", 0, 1, 0, None),
        ("exempt", 0, 2, 0, None),
    ],
)
def test_albedo_with_complete_editor_renders(tmp_path, valid_audit, editor_renders,
                                            case, code, measured, range_failures, reason):
    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    textured = dict(audit["materials"][0], name="qa_albedo", base_map=BASE_MAP, base_color_srgb=[255] * 3,
                    texel_per_m_mean=512, texel_per_m_min=512, texel_per_m_max=512)
    if case == "exempt":
        procedural = dict(textured, name="M_gate_boom")
        del procedural["base_color_srgb"]
        audit["materials"].extend([dict(textured, name="M_sign_test"), procedural])
    elif case != "flat-colour":
        audit["materials"].append(textured)
    if case != "flat-colour":
        size = SOURCE_SIZE if case in SOURCE_CASES else 4
        audit["textures"] = [{"path": BASE_MAP, "est_android_bytes": size * size,
                              "eff_w": size, "eff_h": size, "format": "ASTC_4x4"}]
    valid_audit.write_text(json.dumps(audit), encoding="utf-8")

    texture = tmp_path / "game" / BASE_MAP
    texture.parent.mkdir(parents=True)
    if case in ("in-range", "out-of-range"):
        shade = 128 if case == "in-range" else 5
        Image.new("RGB", (4, 4), (shade,) * 3).save(texture)
    elif case in SOURCE_CASES:
        image = Image.new("RGB", (SOURCE_SIZE, SOURCE_SIZE), (128,) * 3)
        if case == "clustered":
            side = SOURCE_SIZE // 4
            image.paste((5,) * 3, (0, 0, side, side))
        else:
            bad = (5,) * 3
            if case.startswith("alpha-"):
                image = image.convert("RGBA")
                bad += (int(case.removeprefix("alpha-")),)
            for y in range(0, SOURCE_SIZE, 4):
                for x in range(0, SOURCE_SIZE, 4):
                    image.putpixel((x, y), bad)
        image.save(texture)
    elif case == "invalid-image":
        texture.write_bytes(b"not a PNG")
    elif case == "directory":
        texture.mkdir()

    cli = run_evidence(tmp_path)
    assert cli.returncode == code, cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    checks = result["checks"]
    albedo = checks["albedo_histogram"]
    assert result["overall"] == albedo["verdict"] == ("FAIL" if code else "PASS")
    assert albedo["materials_checked"] == measured
    assert albedo["fail"] == range_failures
    assert albedo["texture_errors"] == ([{"name": "qa_albedo", "path": BASE_MAP, "reason": reason}] if reason else [])
    assert albedo["color_errors"] == []
    assert albedo["exempt"] == (["M_sign_test"] if case == "exempt" else [])
    if reason:
        assert f"FAIL qa_albedo: {reason} albedo texture `{BASE_MAP}`" in report
    if range_failures:
        failure, = albedo["failing"]
        expected_mean, expected_fraction = (120.3, 0.0625) if case in SOURCE_CASES else (5.0, 1.0)
        assert failure["mean_srgb"] == expected_mean
        assert failure["outside_frac"] == expected_fraction
        assert f"FAIL qa_albedo: mean {expected_mean}" in report
    elif case == "alpha-127":
        assert albedo["warn"] == 0
    assert checks["editor_renders_complete"]["rendered"] == checks["editor_renders_complete"]["expected"] == 2
    assert checks["frame_exposure"]["frames_checked"] == 2
    assert checks["frame_exposure"]["verdict"] == "PASS"
    assert "2/2 required renders." in report
    assert (tmp_path / albedo["histogram_png"]).is_file()
    assert (tmp_path / result["sheets"]["eye"]["sheet"]).is_file()


@pytest.mark.parametrize(
    "raw_color, case",
    [
        ("[null,5,5]", "flat"),
        ("[1e309,5,5]", "flat"),
        ("[5,5]", "flat"),
        ('["5",5,5]', "flat"),
        ("[true,5,5]", "flat"),
        ("null", "flat"),
        (None, "flat"),
        ("[NaN,5,5]", "flat"),
        ("[" + "9" * 400 + ",5,5]", "flat"),
        ("[5,[5],5]", "flat"),
        ("[null,5,5]", "linear"),
        ("[null,5,5]", "textured-mixed"),
    ],
)
def test_invalid_albedo_color(tmp_path, valid_audit, editor_renders, raw_color, case):
    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    material = dict(audit["materials"][0], name="qa_bad_color", path="Assets/qa_bad_color.mat")
    del material["base_color_srgb"]
    mixed = case == "textured-mixed"
    histogram = tmp_path / "albedo_histogram.png"
    if mixed:
        control = run_evidence(tmp_path)
        assert control.returncode == 0, control.stderr
        expected_histogram = histogram.read_bytes()
        material.update(base_map=BASE_MAP, texel_per_m_mean=512, texel_per_m_min=512, texel_per_m_max=512)
        audit["textures"] = [{"path": BASE_MAP, "est_android_bytes": 16,
                              "eff_w": 4, "eff_h": 4, "format": "ASTC_4x4"}]
        texture = tmp_path / "game" / BASE_MAP
        texture.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), (255, 255, 255)).save(texture)
        audit["materials"].append(material)
    else:
        if case == "linear":
            material["shader"] = "Kamion/World Wire"
        audit["materials"] = [material]
    if raw_color is not None:
        material["base_color_srgb"] = "RAW_COLOR"
    valid_audit.write_text(json.dumps(audit).replace('"RAW_COLOR"', raw_color or ""), encoding="utf-8")

    cli = run_evidence(tmp_path)
    assert cli.returncode == 1, cli.stderr
    assert "Traceback" not in cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    albedo = result["checks"]["albedo_histogram"]
    assert result["overall"] == albedo["verdict"] == "FAIL"
    assert albedo["materials_checked"] == int(mixed)
    assert albedo["fail"] == 0
    assert albedo["texture_errors"] == []
    assert albedo["color_errors"] == [{"name": "qa_bad_color", "path": "Assets/qa_bad_color.mat",
                                       "field": "base_color_srgb",
                                       "reason": "expected an array of three finite JSON numbers"}]
    assert "qa_bad_color (`Assets/qa_bad_color.mat`), field `base_color_srgb`" in report
    if mixed:
        assert histogram.read_bytes() == expected_histogram
