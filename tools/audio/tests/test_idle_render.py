import sys

import numpy as np
import pytest
import soundfile as sf

import idle_render


@pytest.fixture
def render_cli(tmp_path, monkeypatch):
    clip = 0.3 * np.sin(np.arange(1279) * 0.13)
    sf.write(tmp_path / "engine.wav", clip, idle_render.FS)
    sf.write(tmp_path / "road.wav", clip[::-1], idle_render.FS)
    capture = tmp_path / "capture.csv"
    rows = ["# sources;EngineCab;Tyres", "fields"]
    for frame in range(200):
        gain = 0.2 if frame < 50 else 0.5
        rows.append(
            f"{frame / 100:.2f};pull;1500;0;0;0;0;9;36;11|0;"
            f"engine|{gain}|1.01|1|37|0;road|0.1|1|1|53|0"
        )
    capture.write_text("\n".join(rows) + "\n", encoding="utf-8")
    monkeypatch.setattr(idle_render, "DIRS", [tmp_path])
    monkeypatch.setattr(idle_render, "_cache", {})

    def run(name, *args):
        out = tmp_path / f"{name}.wav"
        monkeypatch.setattr(sys, "argv", ["idle_render.py", str(capture), str(out), *args])
        idle_render.main()
        return sf.read(out, dtype="int16")

    return run


@pytest.mark.parametrize(("bounds", "start", "end"), [
    (("--t0", "0.50", "--t1", "1.50"), 24000, 72000),
    (("--t0", "0.50"), 24000, 96000),
    (("--t1", "1.50"), 0, 72000),
    (("--t0", "0", "--t1", "2"), 0, 96000),
    (("--t0", "0.500021", "--t1", "0.500046"), 24001, 24002),
])
def test_range_matches_pcm_slice(render_cli, bounds, start, end):
    full, full_rate = render_cli("full")
    excerpt, rate = render_cli("excerpt", *bounds)

    assert full_rate == rate == 48000
    assert len(full) == 96000
    np.testing.assert_array_equal(excerpt, full[start:end])


@pytest.mark.parametrize("source_filter", [("--only", "EngineCab"), ("--exclude", "engine")])
def test_range_preserves_source_filters(render_cli, source_filter):
    full, _ = render_cli("full")
    filtered, _ = render_cli("filtered", *source_filter)
    excerpt, _ = render_cli("excerpt", *source_filter, "--t0", "0.50", "--t1", "1.50")

    assert not np.array_equal(filtered, full)
    np.testing.assert_array_equal(excerpt, filtered[24000:72000])


@pytest.mark.parametrize(("bounds", "diagnostic"), [
    (("--t0", "0.5", "--t1", "0.5"), "must be less than"),
    (("--t0", "1.5", "--t1", "0.5"), "must be less than"),
    (("--t0", "2"), "must be less than"),
    (("--t0", "-0.000001"), "within the capture"),
    (("--t1", "2.000001"), "within the capture"),
    (("--t0", "nan"), "must be finite"),
    (("--t1", "inf"), "must be finite"),
    (("--t0=-inf",), "must be finite"),
    (("--t0", "0.500001", "--t1", "0.500002"), "select no samples"),
])
def test_invalid_range_fails_before_render_or_write(
    render_cli, tmp_path, monkeypatch, capsys, bounds, diagnostic,
):
    def unexpected_render(*args, **kwargs):
        pytest.fail("invalid range reached the renderer")

    monkeypatch.setattr(idle_render, "render", unexpected_render)
    with pytest.raises(SystemExit) as exc:
        render_cli("invalid", *bounds)

    assert exc.value.code == 2
    assert diagnostic in capsys.readouterr().err
    assert not (tmp_path / "invalid.wav").exists()
