"""PlayOneShot scales AudioSource.volume (Unity 6000.3). One-shot sources must not stay at 0.

Offline: reads the runtime C# only. No Unity, no playback.
"""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
ENGINE = ROOT / "game/Assets/_Project/Audio/EngineAudio.cs"
CONTROLLER = ROOT / "game/Assets/_Project/Gameplay/TruckAudioController.cs"
CAB = ROOT / "game/Assets/_Project/Gameplay/TruckAudioController.CabMechanisms.cs"


def _method_body(src: str, signature: str) -> str:
    start = src.find(signature)
    assert start >= 0, f"missing {signature}"
    brace = src.find("{", start)
    depth = 0
    for i, ch in enumerate(src[brace:], brace):
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return src[brace : i + 1]
    raise AssertionError(f"unclosed {signature}")


def test_engine_oneshot_sources_start_at_unity_volume():
    body = _method_body(ENGINE.read_text(encoding="utf-8"), "AudioSource MakeSource(")
    assert "s.volume = 0f;" not in body
    assert re.search(r"s\.volume\s*=\s*loop\s*\?\s*0f\s*:\s*1f", body)


def test_controller_oneshot_sources_start_at_unity_volume():
    body = _method_body(CONTROLLER.read_text(encoding="utf-8"), "AudioSource Source(")
    assert "s.volume = 0f;" not in body
    assert re.search(r"s\.volume\s*=\s*loop\s*\?\s*0f\s*:\s*1f", body)


def test_trailer_rattle_uses_a_oneshot_source():
    cab = CAB.read_text(encoding="utf-8")
    assert 'Source("TrailerRattle"' in cab
    assert "m_TrailerRattleSource.PlayOneShot(clip, vol)" in cab
    # Source() is the factory; the rattle path never writes .volume before PlayOneShot.
    assert "m_TrailerRattleSource.volume" not in cab


def test_engine_playoneshot_targets_are_oneshot_sources():
    engine = ENGINE.read_text(encoding="utf-8")
    assert '_oneShot = MakeSource("turboLiftoff", null, false,' in engine
    assert '_events = MakeSource("engineEvents", null, false,' in engine
    assert "_events.PlayOneShot(" in engine
    assert "_oneShot.PlayOneShot(" in engine


def test_pneumatics_playoneshot_uses_controller_factory():
    controller = CONTROLLER.read_text(encoding="utf-8")
    assert 'm_OneShot = Source("Pneumatics", null, false,' in controller
    assert "m_OneShot.PlayOneShot(clip, volume)" in controller
