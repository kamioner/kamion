import hashlib
import importlib.util
import math
from pathlib import Path

import pytest
from PIL import Image

spec = importlib.util.spec_from_file_location(
    "b092_light_metrics", Path(__file__).resolve().parents[2] / "scripts/b092-light-metrics.py"
)
metrics = importlib.util.module_from_spec(spec)
spec.loader.exec_module(metrics)


def frame(directory, *, preset="overcast", wb=0, wet=0, ssao=0, gi=1, sun_g=0, sun_b=1,
          far_sun=0, direction="0,0,1", level=100):
    directory.mkdir()
    png = directory / "sample.png"
    Image.new("RGB", (64, 64), (level,) * 3).save(png)
    digest = hashlib.sha256(png.read_bytes()).hexdigest()
    (directory / "stats.txt").write_text(
        f"tier=High lighting={preset} msaa=1 renderScale=1\n"
        f"[LIGHTING] camera=sample pos=0,0,0 dir={direction} vfov=60 ev=15 "
        f"mapScene=World gi={gi} sunG={sun_g} sunB={sun_b} farSun={far_sun} "
        f"preset=LP_{preset.capitalize()} wb={wb} wet={wet} ssao={ssao} pngSha256={digest}\n",
        encoding="utf-8",
    )
    return directory


@pytest.mark.parametrize(("actual", "field"), [
    ({}, None),
    ({"preset": "clear"}, "preset"),
    ({"wb": 0.5}, "wb"),
    ({"wet": 1}, "wet"),
    ({"ssao": 1}, "ssao"),
    ({"gi": 1}, "gi"),
    ({"wet": "nan"}, "wet"),
])
def test_ground_pair_requires_applied_state(tmp_path, actual, field):
    before = frame(tmp_path / "ground-overcast-off", **({"gi": 0} | actual))
    after = frame(tmp_path / "ground-overcast-ambient")
    rois = ["sample=2,2,4,4"]
    if field is None:
        metrics.pair(before, after, rois)
    else:
        with pytest.raises(ValueError, match=field):
            metrics.pair(before, after, rois)


@pytest.mark.parametrize(("kind", "before_name", "after_name", "applied", "field"), [
    ("wet", "ground-overcast-ambient", "ground-overcast-wet", 1, None),
    ("wet", "ground-overcast-ambient", "ground-overcast-wet", 0, "wet"),
    ("ssao", "ssao-overcast-0", "ssao-overcast-1", 1, None),
    ("ssao", "ssao-overcast-0", "ssao-overcast-1", 0, "ssao"),
])
def test_variant_pair_requires_effective_switch(tmp_path, kind, before_name, after_name, applied, field):
    before = frame(tmp_path / before_name)
    after = frame(tmp_path / after_name, **{kind: applied})
    if field is None:
        metrics.pair(before, after, ["sample=2,2,4,4"])
    else:
        with pytest.raises(ValueError, match=field):
            metrics.pair(before, after, ["sample=2,2,4,4"])


def test_pair_requires_planned_transition(tmp_path):
    before = frame(tmp_path / "ground-overcast-ambient")
    after = frame(tmp_path / "ground-clear-baked", preset="clear", far_sun=1)
    with pytest.raises(ValueError, match="plan"):
        metrics.pair(before, after, ["sample=2,2,4,4"])


def test_legacy_audit_without_effective_state_is_rejected(tmp_path):
    before = frame(tmp_path / "ground-overcast-off", gi=0)
    after = frame(tmp_path / "ground-overcast-ambient")
    stats = before / "stats.txt"
    stats.write_text(stats.read_text().split(" preset=")[0] + "\n")
    with pytest.raises(ValueError, match="preset"):
        metrics.pair(before, after, ["sample=2,2,4,4"])


def test_pair_rejects_replaced_png_with_original_audit(tmp_path):
    before = frame(tmp_path / "ground-overcast-off", gi=0)
    after = frame(tmp_path / "ground-overcast-ambient", level=125)
    (before / "sample.png").write_bytes((after / "sample.png").read_bytes())
    with pytest.raises(ValueError, match="pngSha256"):
        metrics.pair(before, after, ["sample=2,2,4,4"])


@pytest.mark.parametrize("wb0", [0, 0.5])
def test_sky_requires_actual_wb_adaptation(tmp_path, capsys, wb0):
    for preset, sun in (("clear", 200), ("overcast", 200), ("lowsun", 60)):
        for offset in (0, 90, 180, "180-wb0") if preset == "lowsun" else (0, 90, 180):
            yaw = math.radians(sun + int(str(offset).split("-")[0]))
            elevation = math.radians(5)
            direction = f"{math.sin(yaw) * math.cos(elevation)},{math.sin(elevation)},{math.cos(yaw) * math.cos(elevation)}"
            wb = wb0 if offset == "180-wb0" else 0.5 if preset == "lowsun" else 0
            frame(tmp_path / f"sky-{preset}-{offset}", preset=preset, wb=wb, direction=direction)
    if wb0 == 0:
        metrics.sky(tmp_path)
        assert len(capsys.readouterr().out.splitlines()) == 51
    else:
        with pytest.raises(ValueError, match="wb"):
            metrics.sky(tmp_path)
