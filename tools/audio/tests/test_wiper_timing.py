import csv
import math
import shutil
import sys
import wave

import numpy as np
import pytest

import wiper_timing
from wiper_timing import Event, friction, friction_marks, load_cycles, measure


def test_friction_marks_follow_high_frequency_bursts():
    rate = 8000
    t = np.arange(rate) / rate
    motor = np.sin(2 * np.pi * 120 * t)
    bursts = sum(np.exp(-((t - center) / 0.045) ** 2) for center in (0.25, 0.75))
    samples = motor + bursts * np.sin(2 * np.pi * 1500 * t)

    envelope = friction(samples, rate)
    outbound, trough, returning = np.array(friction_marks(envelope)) / rate

    assert outbound == pytest.approx(0.25, abs=0.005)
    assert returning == pytest.approx(0.75, abs=0.005)
    assert 0.45 <= trough <= 0.55
    assert envelope[rate // 2] < envelope[rate // 4] / 100


@pytest.mark.parametrize(("cycle_ms", "click_peak"), ((1200, 3), (800, 3), (800, 0)))
def test_pitch_scales_sweep_cues_and_park_click_uses_park_event(cycle_ms, click_peak):
    start = Event("start", 1200, 0, cycle_ms)
    reverse = Event("reverse", start.ms + cycle_ms / 2 + 1, 0.501, cycle_ms)
    park = Event("park", start.ms + cycle_ms + 1, 0, cycle_ms)
    envelope = np.full(1200, 0.5)
    envelope[[300, 600, 900]] = [1, 0.1, 1]
    click = np.zeros(100)
    click[click_peak] = -1

    result = measure((start, reverse, park), (1000, envelope), (1000, click))

    assert result["pitch"] == pytest.approx(1200 / cycle_ms)
    assert result["out_after_start_ms"] == pytest.approx(cycle_ms / 4)
    assert result["trough_from_reverse_ms"] == pytest.approx(-1)
    assert result["return_from_reverse_ms"] == pytest.approx(cycle_ms / 4 - 1)
    assert result["return_from_park_ms"] == pytest.approx(-cycle_ms / 4 - 1)
    assert result["click_after_park_ms"] == click_peak


@pytest.mark.parametrize("name", ("wiper_park.wav", "wiper_park_cab.wav"))
def test_cli_rejects_silent_park_clip_without_publishing(audit, capsys, name):
    clips, output = audit
    silent = clips / name
    with wave.open(str(silent), "rb") as wav:
        params = wav.getparams()
    with wave.open(str(silent), "wb") as wav:
        wav.setparams(params)
        wav.writeframes(bytes(params.nframes * params.sampwidth))
    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code != 0
    captured = capsys.readouterr()
    assert name in captured.err
    assert "no non-zero PCM samples" in captured.err
    assert not captured.out
    assert not output.exists()


@pytest.mark.parametrize(("pcm", "stroke", "reason"), (
    ("silent", "outbound", "no non-zero PCM samples"),
    ("outbound-only", "return", "no non-zero PCM samples"),
    ("flat", "outbound", "below PCM16 resolution"),
))
def test_cli_rejects_unmeasurable_sweep_without_publishing(audit, capsys, pcm, stroke, reason):
    clips, output = audit
    wav = clips / "wiper_dry_cab.wav"
    rate = 8000
    samples = np.zeros(rate, dtype="<i2")
    if pcm == "outbound-only":
        t = np.arange(rate // 2) / rate
        samples[:len(t)] = 10000 * np.cos(2 * np.pi * 1500 * (t + 1 / rate))
        # A peak at the split can leak into an entirely mute return stroke.
        assert wiper_timing.friction(samples / 32768, rate)[len(t):].max() > 0.1
    elif pcm == "flat":
        samples.fill(10000)
    write_pcm(wav, rate, samples)

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    captured = capsys.readouterr()
    assert str(wav) in captured.err
    assert f"{stroke} stroke has no measurable friction peak" in captured.err
    assert reason in captured.err
    assert not output.exists()


def test_cli_reports_both_strokes_with_empty_db_for_zero_trough(audit):
    clips, output = audit
    wav = clips / "wiper_dry_cab.wav"
    rate = 8000
    t = np.arange(rate) / rate
    bursts = ((0.15 < t) & (t < 0.35)) | ((0.65 < t) & (t < 0.85))
    samples = (10000 * bursts * np.sin(2 * np.pi * 1500 * t)).astype("<i2")
    write_pcm(wav, rate, samples)

    wiper_timing.main()

    assert {path.name for path in output.iterdir()} == {
        "wav-inputs.csv", "wav-timing.csv", "01-przed-pitch.png", "02-po-pitch.png",
    }
    with (output / "wav-timing.csv").open(newline="", encoding="utf-8") as stream:
        rows = list(csv.DictReader(stream))
    fast = next(row for row in rows if (row["scenario"], row["weather"], row["perspective"])
                == ("Fast", "dry", "cab"))
    assert 15 < float(fast["out_after_start_ms"]) < 35
    assert 15 < float(fast["return_from_reverse_ms"]) < 35
    assert fast["trough_vs_quieter_peak_db"] == ""
    assert all(not value or math.isfinite(float(value)) for value in
               (row["trough_vs_quieter_peak_db"] for row in rows))


@pytest.fixture
def audit(tmp_path, monkeypatch):
    clips = tmp_path / "clips"
    clips.mkdir()
    for source in wiper_timing.CLIPS.glob("wiper*.wav"):
        shutil.copyfile(source, clips / source.name)
    trace = write_cycle_trace(tmp_path, 100)
    output = tmp_path / "report"
    monkeypatch.setattr(wiper_timing, "CLIPS", clips)
    monkeypatch.setattr(sys, "argv", ["wiper_timing.py", str(trace), str(output)])
    return clips, output


def write_pcm(path, rate, samples):
    with wave.open(str(path), "wb") as wav:
        wav.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        wav.writeframes(samples.tobytes())


def test_off_rejects_audio_triggers(tmp_path):
    trace = tmp_path / "events.csv"
    trace.write_text("scenario,event,t_ms,phase,cycle_ms\nOff,start,0,0,1200\n", encoding="utf-8")
    with pytest.raises(ValueError, match="Off emitted events"):
        load_cycles(trace)


@pytest.mark.parametrize("declared_ms", (100, 99, 101))
def test_complete_cycles_allow_one_trace_sample_of_rounding(tmp_path, declared_ms):
    cycles = load_cycles(write_cycle_trace(tmp_path, declared_ms))

    start, _, park = cycles["Fast"][0]
    assert start.cycle_ms == declared_ms
    assert park.ms - start.ms == 100


@pytest.mark.parametrize("declared_ms", (10, 98, 102, 0, float("inf")))
def test_complete_cycles_reject_inconsistent_declared_duration(tmp_path, declared_ms):
    trace = write_cycle_trace(tmp_path, declared_ms)

    with pytest.raises(
        ValueError, match=rf"Fast at 0 ms: declared cycle {declared_ms:g} ms, observed start-to-park 100 ms"
    ):
        load_cycles(trace)


@pytest.mark.parametrize(("observed_ms", "phase"), (
    (149, "0.5"),
    (152, "0.5"),
    (150, "0.49"),
    (150, "0.9"),
))
def test_cli_rejects_inconsistent_reversal_without_publishing(audit, capsys, observed_ms, phase):
    _, output = audit
    trace = output.parent / "events.csv"
    contents = trace.read_text(encoding="utf-8")
    trace.write_text(contents.replace("Fast,reverse,150,0.5,100",
                                      f"Fast,reverse,{observed_ms},{phase},100"), encoding="utf-8")

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    error = capsys.readouterr().err
    assert f"Fast cycle 2: reverse at {observed_ms} ms" in error
    assert "expected [150, 151] ms" in error
    assert not output.exists()


@pytest.mark.parametrize(("observed_ms", "phase"), ((150, "0.5"), (151, "0.51")))
def test_reversal_accepts_both_window_boundaries(tmp_path, observed_ms, phase):
    trace = write_cycle_trace(tmp_path, 100)
    contents = trace.read_text(encoding="utf-8")
    trace.write_text(contents.replace("Fast,reverse,150,0.5,100",
                                      f"Fast,reverse,{observed_ms},{phase},100"), encoding="utf-8")

    cycles = load_cycles(trace)

    assert cycles["Fast"][1][1].ms == observed_ms


@pytest.mark.parametrize("dwell_ms", (2399, 2400, 2401))
def test_intermittent_accepts_nominal_pause_and_one_sample_on_either_side(tmp_path, dwell_ms):
    trace = write_cycle_trace(tmp_path, 100, dwell_ms)
    cycles = load_cycles(trace)

    previous, following = cycles["Intermittent"]
    assert following[0].ms - previous[2].ms == dwell_ms
    for mode in ("Slow", "Fast"):
        previous, following = cycles[mode]
        assert following[0].ms == previous[2].ms


@pytest.mark.parametrize(("dwell_ms", "tail_size"), (
    (1, 0), (2398, 0), (2402, 0), (1, 1), (2402, 2),
))
def test_cli_rejects_intermittent_pause_without_publishing(audit, capsys, dwell_ms, tail_size):
    _, output = audit
    trace = write_cycle_trace(output.parent, 100, dwell_ms, tail_size)

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    error = capsys.readouterr().err
    pair = "2->3" if tail_size else "1->2"
    assert str(trace) in error
    assert f"Intermittent cycles {pair}: observed dwell {dwell_ms} ms" in error
    assert "expected 2400 ms (tolerance 1 ms)" in error
    assert not output.exists()


def test_valid_intermittent_pause_before_final_start_keeps_complete_cycles(tmp_path):
    trace = write_cycle_trace(tmp_path, 100, tail_size=1)
    assert len(load_cycles(trace)["Intermittent"]) == 2


def write_cycle_trace(tmp_path, fast_duration_ms, dwell_ms=2400, tail_size=0):
    trace = tmp_path / "events.csv"
    rows = ["scenario,event,t_ms,phase,cycle_ms"]
    for scenario, starts in (
        ("Intermittent", (0, 100 + (2400 if tail_size else dwell_ms))), ("Slow", (0, 100)),
        ("Fast", (0, 100)), ("FastToOff", (0,)),
    ):
        duration = fast_duration_ms if scenario == "Fast" else 100
        reverse_offset, reverse_phase = 50, 0.5
        if math.isfinite(duration) and duration > 0:
            reverse_offset = math.ceil(duration / 2)
            reverse_phase = reverse_offset / duration
        for start in starts:
            rows.extend((
                f"{scenario},start,{start},0,{duration}",
                f"{scenario},reverse,{start + reverse_offset},{reverse_phase},{duration}",
                f"{scenario},park,{start + 100},0,{duration}",
            ))
        if scenario == "Intermittent" and tail_size:
            tail_start = starts[-1] + 100 + dwell_ms
            tail = [f"Intermittent,start,{tail_start},0,100",
                    f"Intermittent,reverse,{tail_start + 50},0.5,100"]
            rows.extend(tail[:tail_size])
    rows.append("FastToOff,switch_off,20,0.2,100")
    trace.write_text("\n".join(rows) + "\n", encoding="utf-8")
    return trace
