import re

import numpy as np
import pytest
import soundfile as sf
from scipy.io import wavfile

import b166_indicator_ab as indicator


RATE = 48_000
HALF_CYCLE = 16_000


@pytest.fixture
def relay_sources(tmp_path, monkeypatch):
    audio = tmp_path / "audio"
    monkeypatch.setattr(indicator, "ROOT", tmp_path)
    monkeypatch.setattr(indicator, "AUDIO", audio)
    monkeypatch.setattr(indicator, "PAIRS", {
        "first": ("Generated", "first_tick", "first_tock"),
        "second": ("Generated", "second_tick", "second_tock"),
    })
    clips = audio / "Generated/Clips/sfx"
    clips.mkdir(parents=True)
    output = tmp_path / "artifacts" / "preview"
    return clips, output


def write_relay(path, frames):
    samples = np.zeros(frames, dtype=np.float32)
    samples[0] = 0.125
    samples[-1] = -0.125
    sf.write(path, samples, RATE, subtype="FLOAT")
    return samples


def test_preview_preserves_clip_at_half_cycle_limit(relay_sources):
    clips, output = relay_sources
    tick = write_relay(clips / "first_tick.wav", HALF_CYCLE)
    tock = write_relay(clips / "first_tock.wav", HALF_CYCLE - 1)
    write_relay(clips / "second_tick.wav", HALF_CYCLE)
    write_relay(clips / "second_tock.wav", HALF_CYCLE)

    indicator.run(output)

    rate, preview = wavfile.read(output / "first-AB.wav")
    assert rate == RATE
    assert len(preview) == 16 * HALF_CYCLE + RATE
    expected_cycle = np.concatenate([tick, tock, [0.0]])
    np.testing.assert_array_equal(preview[:8 * HALF_CYCLE], np.tile(expected_cycle, 4))
    assert not preview[8 * HALF_CYCLE:8 * HALF_CYCLE + RATE].any()


def test_preview_rejects_clip_one_sample_over_limit(relay_sources):
    clips, output = relay_sources
    write_relay(clips / "first_tick.wav", HALF_CYCLE)
    write_relay(clips / "first_tock.wav", HALF_CYCLE)
    write_relay(clips / "second_tick.wav", HALF_CYCLE)
    write_relay(clips / "second_tock.wav", HALF_CYCLE + 1)

    message = "second: second_tock.wav has 16001 samples; maximum is 16000"
    with pytest.raises(ValueError, match=re.escape(message)):
        indicator.run(output)

    assert not output.exists()
