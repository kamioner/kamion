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


@pytest.mark.parametrize(("name", "missing_bytes"), (
    ("wiper_dry_cab.wav", 19200),
    ("wiper_park_cab.wav", 4800),
    ("wiper_dry_cab.wav", 1),
    ("wiper_park_cab.wav", 1),
))
@pytest.mark.parametrize("existing_report", (False, True))
def test_cli_rejects_truncated_pcm_without_publishing(
        audit, capsys, name, missing_bytes, existing_report):
    clips, output = audit
    wav = clips / name
    with wave.open(str(wav), "rb") as source:
        expected = source.getnframes() * source.getnchannels() * source.getsampwidth()
    wav.write_bytes(wav.read_bytes()[:-missing_bytes])
    previous = {}
    if existing_report:
        output.mkdir()
        previous = {name: name.encode() for name in (
            "wav-inputs.csv", "wav-timing.csv", "01-przed-pitch.png", "02-po-pitch.png",
        )}
        for filename, contents in previous.items():
            (output / filename).write_bytes(contents)

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    captured = capsys.readouterr()
    assert captured.err == (
        f"{wav}: expected {expected} PCM bytes, read {expected - missing_bytes}\n"
    )
    assert not captured.out
    if existing_report:
        assert {path.name: path.read_bytes() for path in output.iterdir()} == previous
    else:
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
    assert 120 < float(fast["out_after_start_ms"]) < 280
    assert 120 < float(fast["return_from_reverse_ms"]) < 280
    assert fast["trough_vs_quieter_peak_db"] == ""
    assert all(not value or math.isfinite(float(value)) for value in
               (row["trough_vs_quieter_peak_db"] for row in rows))


@pytest.fixture
def audit(tmp_path, monkeypatch):
    clips = tmp_path / "clips"
    clips.mkdir()
    for source in wiper_timing.CLIPS.glob("wiper*.wav"):
        shutil.copyfile(source, clips / source.name)
    trace = write_cycle_trace(tmp_path)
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


@pytest.mark.parametrize(("column", "duplicate"), [
    (column, duplicate)
    for column in ("scenario", "event", "t_ms", "phase", "cycle_ms")
    for duplicate in (False, True)
])
def test_cli_validates_required_trace_columns_before_records(audit, capsys, column, duplicate):
    _, output = audit
    trace = output.parent / "events.csv"
    columns = ["scenario", "event", "t_ms", "phase", "cycle_ms"]
    if duplicate:
        columns.append(column)
    else:
        columns.remove(column)
    trace.write_text(",".join(columns) + "\ninvalid record\n", encoding="utf-8")

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    assert capsys.readouterr().err == (
        f"{trace}: expected exactly one trace column {column!r}, found {2 if duplicate else 0}\n"
    )
    assert not output.exists()


@pytest.mark.parametrize("observed_ms", (800, 799, 801))
def test_complete_cycles_allow_one_trace_sample_of_rounding(tmp_path, observed_ms):
    cycles = load_cycles(write_cycle_trace(tmp_path, fast_observed_ms=observed_ms))

    start, _, park = cycles["Fast"][0]
    assert start.cycle_ms == 800
    assert park.ms - start.ms == observed_ms


@pytest.mark.parametrize("declared_ms", (10, 798, 802, 0, float("inf")))
def test_complete_cycles_reject_inconsistent_declared_duration(tmp_path, declared_ms):
    trace = write_cycle_trace(tmp_path, fast_duration_ms=declared_ms, fast_observed_ms=800)

    with pytest.raises(
        ValueError, match=rf"Fast at 0 ms: declared cycle {declared_ms:g} ms, observed start-to-park 800 ms"
    ):
        load_cycles(trace)


@pytest.mark.parametrize(("observed_ms", "phase"), (
    (1199, "0.5"),
    (1202, "0.5"),
    (1200, "0.49"),
    (1200, "0.9"),
))
def test_cli_rejects_inconsistent_reversal_without_publishing(audit, capsys, observed_ms, phase):
    _, output = audit
    trace = output.parent / "events.csv"
    contents = trace.read_text(encoding="utf-8")
    trace.write_text(contents.replace("Fast,reverse,1200,0.5,800",
                                      f"Fast,reverse,{observed_ms},{phase},800"), encoding="utf-8")

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    error = capsys.readouterr().err
    assert f"Fast cycle 2: reverse at {observed_ms} ms" in error
    assert "expected [1200, 1201] ms" in error
    assert not output.exists()


@pytest.mark.parametrize(("observed_ms", "phase"), ((1200, "0.5"), (1201, "0.50125")))
def test_reversal_accepts_both_window_boundaries(tmp_path, observed_ms, phase):
    trace = write_cycle_trace(tmp_path)
    contents = trace.read_text(encoding="utf-8")
    trace.write_text(contents.replace("Fast,reverse,1200,0.5,800",
                                      f"Fast,reverse,{observed_ms},{phase},800"), encoding="utf-8")

    cycles = load_cycles(trace)

    assert cycles["Fast"][1][1].ms == observed_ms


@pytest.mark.parametrize(("start_phase", "reverse_event", "error"), (
    ("0.2", "", "start at 1600 ms (phase 0.2), expected phase 0"),
    ("0", "Fast,reverse,1700,0.5,800\n", "reverse at 1700 ms (phase 0.5)"),
    ("0", "Fast,reverse,2001,0.1,800\n", "reverse at 2001 ms (phase 0.1)"),
))
@pytest.mark.parametrize("existing_report", (False, True))
def test_cli_rejects_invalid_final_cycle_without_publishing(
        audit, capsys, start_phase, reverse_event, error, existing_report):
    _, output = audit
    trace = output.parent / "events.csv"
    with trace.open("a", encoding="utf-8") as stream:
        stream.write(f"Fast,start,1600,{start_phase},800\n{reverse_event}")
    if existing_report:
        output.mkdir()
        (output / "wav-timing.csv").write_bytes(b"existing measurement")

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    captured = capsys.readouterr()
    assert f"{trace}: Fast cycle 3: {error}" in captured.err
    if reverse_event:
        assert "expected [2000, 2001] ms" in captured.err
        assert "phase 0.5 to 0.50125" in captured.err
    assert not captured.out
    if existing_report:
        assert {file.name: file.read_bytes() for file in output.iterdir()} == {
            "wav-timing.csv": b"existing measurement",
        }
    else:
        assert not output.exists()


@pytest.mark.parametrize("reverse_event", (
    "", "Fast,reverse,2000,0.5,800\n", "Fast,reverse,2001,0.50125,800\n",
))
def test_valid_final_cycle_keeps_only_complete_cycles(tmp_path, reverse_event):
    trace = write_cycle_trace(tmp_path)
    expected = load_cycles(trace)
    with trace.open("a", encoding="utf-8") as stream:
        stream.write(f"Fast,start,1600,0,800\n{reverse_event}")

    assert load_cycles(trace) == expected


@pytest.mark.parametrize("dwell_ms", (2399, 2400, 2401))
def test_intermittent_accepts_nominal_pause_and_one_sample_on_either_side(tmp_path, dwell_ms):
    trace = write_cycle_trace(tmp_path, dwell_ms=dwell_ms)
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
    trace = write_cycle_trace(output.parent, dwell_ms=dwell_ms, tail_size=tail_size)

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
    trace = write_cycle_trace(tmp_path, tail_size=1)
    assert len(load_cycles(trace)["Intermittent"]) == 2


@pytest.mark.parametrize(("swap_modes", "fast_to_off_ms", "error"), (
    (True, 800, "Slow cycle 1: declared cycle 800 ms, expected 1200 ms"),
    (False, 1200, "FastToOff cycle 1: declared cycle 1200 ms, expected 800 ms"),
))
def test_cli_rejects_duration_for_scenario(audit, capsys, swap_modes, fast_to_off_ms, error):
    _, output = audit
    trace = write_cycle_trace(output.parent, fast_to_off_ms=fast_to_off_ms)
    if swap_modes:
        contents = trace.read_text(encoding="utf-8")
        trace.write_text(contents.replace("Slow,", "Swap,").replace("Fast,", "Slow,")
                         .replace("Swap,", "Fast,"), encoding="utf-8")

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    assert error in capsys.readouterr().err
    assert not output.exists()


def test_duration_validation_includes_final_incomplete_cycle(tmp_path):
    trace = write_cycle_trace(tmp_path, tail_size=2)
    contents = trace.read_text(encoding="utf-8")
    trace.write_text(contents.replace("Intermittent,reverse,7800,0.5,1200",
                                      "Intermittent,reverse,7800,0.5,800"), encoding="utf-8")

    with pytest.raises(ValueError, match="Intermittent cycle 3: declared cycle 800 ms, expected 1200 ms"):
        load_cycles(trace)


@pytest.mark.parametrize(("marker", "reason"), (
    ("200,NaN,800", "phase nan, expected 0 < phase < 0.5"),
    ("200,0.75,800", "phase 0.75, expected 0 < phase < 0.5"),
    ("200,0,800", "phase 0, expected 0 < phase < 0.5"),
    ("200,0.5,800", "phase 0.5, expected 0 < phase < 0.5"),
    ("200,0.25,1200", "declared cycle 1200 ms, expected 800 ms"),
    ("402,0.25,800", "at 402 ms, expected a time strictly between start"),
))
@pytest.mark.parametrize("existing_report", (False, True))
def test_cli_rejects_invalid_fast_to_off_marker(audit, capsys, marker, reason, existing_report):
    _, output = audit
    trace = output.parent / "events.csv"
    contents = trace.read_text(encoding="utf-8")
    trace.write_text(contents.replace("switch_off,200,0.25,800", f"switch_off,{marker}"),
                     encoding="utf-8")
    previous = {}
    if existing_report:
        output.mkdir()
        for name in ("wav-inputs.csv", "wav-timing.csv", "01-przed-pitch.png", "02-po-pitch.png"):
            path = output / name
            path.write_bytes(name.encode())
            previous[name] = (path.read_bytes(), path.stat().st_mtime_ns)

    with pytest.raises(SystemExit) as exc:
        wiper_timing.main()

    assert exc.value.code == 1
    captured = capsys.readouterr()
    assert captured.err.startswith(f"{trace}: FastToOff switch_off: ")
    assert reason in captured.err
    assert not captured.out
    if existing_report:
        assert {path.name: (path.read_bytes(), path.stat().st_mtime_ns)
                for path in output.iterdir()} == previous
    else:
        assert not output.exists()


def write_cycle_trace(tmp_path, *, fast_duration_ms=800, fast_observed_ms=800,
                      dwell_ms=2400, tail_size=0, fast_to_off_ms=800):
    trace = tmp_path / "events.csv"
    rows = ["scenario,event,t_ms,phase,cycle_ms"]
    for scenario, duration, observed_ms, starts in (
        ("Intermittent", 1200, 1200, (0, 1200 + (2400 if tail_size else dwell_ms))),
        ("Slow", 1200, 1200, (0, 1200)),
        ("Fast", fast_duration_ms, fast_observed_ms, (0, fast_observed_ms)),
        ("FastToOff", fast_to_off_ms, fast_to_off_ms, (0,)),
    ):
        reverse_offset, reverse_phase = observed_ms // 2, 0.5
        if math.isfinite(duration) and duration > 0:
            reverse_offset = math.ceil(duration / 2)
            reverse_phase = reverse_offset / duration
        for start in starts:
            rows.extend((
                f"{scenario},start,{start},0,{duration}",
                f"{scenario},reverse,{start + reverse_offset},{reverse_phase},{duration}",
                f"{scenario},park,{start + observed_ms},0,{duration}",
            ))
        if scenario == "Intermittent" and tail_size:
            tail_start = starts[-1] + observed_ms + dwell_ms
            tail = [f"Intermittent,start,{tail_start},0,{duration}",
                    f"Intermittent,reverse,{tail_start + duration / 2:g},0.5,{duration}"]
            rows.extend(tail[:tail_size])
    rows.append(f"FastToOff,switch_off,200,{200 / fast_to_off_ms},{fast_to_off_ms}")
    trace.write_text("\n".join(rows) + "\n", encoding="utf-8")
    return trace
