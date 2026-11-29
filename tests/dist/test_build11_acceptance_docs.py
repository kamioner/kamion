import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]


def test_acceptance_uses_current_settings_labels():
    ui = ROOT / "game/Assets/_Project/UI"
    mirror_texts = (ui / "Settings/PcSettingsTexts.cs").read_text(encoding="utf-8")
    control_panel = (ui / "ControlSettingsPanel.cs").read_text(encoding="utf-8")
    mirror = re.search(r'\bMirrorWide = "([^"]+)"', mirror_texts)[1]
    sound, synthesis, recordings = re.search(
        r'Segment\(content, right, ref y, "([^"]+)", "([^"]+)", "([^"]+)".*ElevenLabsEngine',
        control_panel,
    ).groups()

    docs = ROOT / "docs/owner"
    acceptance = (docs / "ODBIOR-11.md").read_text(encoding="utf-8")
    assert acceptance.count(f"**{mirror}**") >= 2
    for label in (sound, synthesis, recordings):
        assert f"**{label}**" in acceptance
    assert "ElevenLabs" not in acceptance

    changelog = (docs / "CO-NOWEGO-11.md").read_text(encoding="utf-8")
    assert "i otworzyć menu" not in changelog
