"""Static bindings of the GPS voice pack to the navigation code (ADR 0328, ADR 0329; task mistral-glos-gps-s25).

No Unity, no ElevenLabs (D96: no external services, no new recordings). Checks:
- every message the navigation can order (NavVoice.PlanBand path) has a recording in
  game/Assets/_Project/Audio/Voice/gps_manifest.json and a WAV on disk;
- every recording in the manifest is ordered by the code, except the documented
  GPS_B14 #1/#2 (superseded by B15 nominative names, ADR 0329);
- manifest key / file / text match tools/audio/gps/pack.py (key == GPS_B{block:02d}_{index:02d},
  file == Gps/<key>.wav, text == pack text, WAV is RIFF with matching SHA-256);
- the distance-band order in NavVoice.cs (BandM / BandBlock) matches the pack texts
  (2 km / 1 km / 500 / 300 / 200 / 100 m / "Teraz") and the manoeuvre / street / ring /
  "then" / lane index mappings point at pack entries with the expected text.
"""
import hashlib
import json
import re
from pathlib import Path

from tools.audio.gps.pack import PACK

ROOT = Path(__file__).resolve().parents[2]
NAV_VOICE_CS = ROOT / "game/Assets/_Project/Core/Navigation/NavVoice.cs"
VOICE_DIR = ROOT / "game/Assets/_Project/Audio/Voice"
MANIFEST = VOICE_DIR / "gps_manifest.json"

PACK_MAP = {(block, index): text for block, items in PACK.items() for index, text in items}
PACK_KEYS = set(PACK_MAP)

# Distance prefix of each band block; band 0/1 share block B06 (2 km / 1 km variants inside it).
BAND_PREFIX = {1: "Teraz", 2: "Za sto metrów", 3: "Za dwieście metrów", 4: "Za trzysta metrów",
               5: "Za pięćset metrów"}
MANEUVER_ORDER = ["Right", "Left", "SlightRight", "SlightLeft", "SharpRight", "SharpLeft", "UTurn", "Roundabout"]
KM_ORDER = ["Right", "Left", "SlightRight", "SlightLeft", "Roundabout"]
# Street name (nominative, as in the road graph) -> expected pack sentence (accusative).
STREET_TEXT = {
    "Generała Władysława Andersa": "w ulicę Generała Władysława Andersa.",
    "Generała Stanisława Maczka": "w ulicę Generała Stanisława Maczka.",
    "Aleja Tysiąclecia Państwa Polskiego": "w aleję Tysiąclecia Państwa Polskiego.",
    "Bitwy Białostockiej": "w ulicę Bitwy Białostockiej.",
    "Białostoczek": "w ulicę Białostoczek.",
    "Kombatantów": "w ulicę Kombatantów.",
    "Michała Motoszko": "w ulicę Michała Motoszko.",
    "Stefana Batorego": "w ulicę Stefana Batorego.",
    "Władysława Bełzy": "w ulicę Władysława Bełzy.",
    "Wileńska": "w Wileńską.",
    "Sokólska": "w Sokólską.",
    "Grodzieńska": "w Grodzieńską.",
    "Brzeska": "w Brzeską.",
    "Buska": "w Buską.",
    "Kowieńska": "w Kowieńską.",
    "Lidzka": "w Lidzką.",
    "Olsztyńska": "w Olsztyńską.",
    "Racławicka": "w Racławicką.",
    "Sitarska": "w Sitarską.",
    "Skidelska": "w Skidelską.",
    "Wołkowyska": "w Wołkowyską.",
    "Łańcucka": "w Łańcucką.",
    "Świsłocka": "w Świsłocką.",
}


def _body(src: str, signature: str) -> str:
    """Body of a C# method, from its signature to the matching closing brace."""
    start = src.index(signature)
    brace = src.index("{", start)
    depth = 0
    for i in range(brace, len(src)):
        if src[i] == "{":
            depth += 1
        elif src[i] == "}":
            depth -= 1
            if depth == 0:
                return src[brace:i + 1]
    raise ValueError("unbalanced braces in " + signature)


def _nav_source() -> str:
    return NAV_VOICE_CS.read_text(encoding="utf-8")


def _literals(*bodies: str) -> set[tuple[int, int]]:
    found = {(int(b), int(i)) for body in bodies for b, i in re.findall(r"new VoiceClip\((\d+),\s*(\d+)\)", body)}
    return found - {(0, 0)}  # (0, 0) is the "no clip" sentinel


def _orderable_keys() -> set[tuple[int, int]]:
    """Keys NavVoice.PlanBand can emit, derived from the C# source (mirrors the C# logic)."""
    src = _nav_source()
    # Only the planning path counts as "used": PlanBand plus the clip mappers it calls.
    # RoundaboutNameClip (B14) is deliberately excluded - ADR 0329 replaced it with B15.
    bodies = [_body(src, "public static int PlanBand"), _body(src, "public static VoiceClip StreetClip"),
              _body(src, "public static VoiceClip RoundaboutExitClip"),
              _body(src, "public static VoiceClip RoundaboutNominativeClip"),
              _body(src, "public static VoiceClip ThenClip"), _body(src, "public static VoiceClip LaneClip")]
    keys = _literals(*bodies)
    band_block = [int(x) for x in re.search(r"BandBlock = \{([^}]*)\}", src).group(1).split(",")]
    man_index = {m: int(v) for m, v in re.findall(r"case Maneuver\.(\w+): return (\d+);", src)}
    km_base = {m for m in re.findall(r"m == Maneuver\.(\w+) \? \d+", src)}
    for band in range(len(band_block)):
        blk = band_block[band]
        if blk == 6:  # ManIndexKm: km variants 1..5, +5 for the 2 km band (band 0)
            for i in range(1, 6):
                keys.add((6, i + (5 if band == 0 else 0)))
            for m, i in man_index.items():  # no km variant (sharp / U-turn): 500 m block fallback
                if m not in km_base:
                    keys.add((5, i))
        else:
            keys |= {(blk, i) for i in man_index.values()}
    keys |= {(7, e) for e in range(1, 6)}  # new VoiceClip(7, exit) for exits 1..5
    return keys


def test_every_ordered_message_has_a_recording():
    keys = _orderable_keys()
    assert keys <= PACK_KEYS, f"ordered but not in pack: {sorted(keys - PACK_KEYS)}"
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    manifest_keys = {(c["block"], c["index"]) for c in manifest["clips"]}
    missing = sorted(keys - manifest_keys)
    assert not missing, f"ordered but no recording in gps_manifest.json: {missing}"
    assert len(keys) == 98  # same count as GpsVoiceImporter.RequiredKeys() / NavVoicePackTests


def test_every_recording_is_ordered_except_documented_b14():
    keys = _orderable_keys()
    unused = PACK_KEYS - keys
    # B14 #1/#2 ("na rondzie ...") were superseded by the B15 nominative clips (ADR 0329) and stay
    # in the pack/manifest on purpose; NavVoicePackTests asserts the same manifest-only pair.
    assert unused == {(14, 1), (14, 2)}, f"unexpected unused recordings: {sorted(unused)}"


def test_manifest_matches_pack_key_file_text_and_wav():
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    clips = manifest["clips"]
    assert manifest["clip_count"] == len(clips)
    assert {(c["block"], c["index"]) for c in clips} == PACK_KEYS
    seen = set()
    for clip in clips:
        block, index = clip["block"], clip["index"]
        k = f"GPS_B{block:02d}_{index:02d}"
        assert clip["key"] == k, clip
        assert k not in seen, f"duplicate {k}"
        seen.add(k)
        assert clip["file"] == f"Gps/{k}.wav", clip
        assert PACK_MAP[(block, index)] == clip["text"], f"{k}: manifest {clip['text']!r} != pack {PACK_MAP[(block, index)]!r}"
        wav = VOICE_DIR / clip["file"]
        assert wav.is_file(), f"missing WAV {wav}"
        data = wav.read_bytes()
        assert len(data) > 1000, f"{k}: {len(data)} B - LFS pointer instead of audio?"
        assert data[:4] == b"RIFF" and data[8:12] == b"WAVE", f"{k}: not RIFF/WAVE"
        assert hashlib.sha256(data).hexdigest() == clip["sha256"].lower(), f"{k}: SHA-256 mismatch"


def test_distance_bands_match_pack_order():
    src = _nav_source()
    band_m = [float(x.strip().rstrip("f")) for x in re.search(r"BandM = \{([^}]*)\}", src).group(1).split(",")]
    band_block = [int(x) for x in re.search(r"BandBlock = \{([^}]*)\}", src).group(1).split(",")]
    now_band = int(re.search(r"NowBand = (\d+)", src).group(1))
    assert band_m == [2000.0, 1000.0, 500.0, 300.0, 200.0, 100.0]  # strictly decreasing
    assert band_block == [6, 6, 5, 4, 3, 2, 1] and band_block[now_band] == 1
    # Band -> pack prefix: 2 km and 1 km live in B06 (#6..10 / #1..5), then B05..B02, "Teraz" = B01.
    assert all(t.startswith("Za dwa kilometry") for _, t in PACK[6][5:])
    assert all(t.startswith("Za kilometr ") for _, t in PACK[6][:5])
    for band in range(len(band_m)):
        blk = band_block[band]
        if blk == 6:
            continue
        prefix = BAND_PREFIX[blk]
        assert all(t.startswith(prefix + " ") for _, t in PACK[blk]), f"band {band} -> B{blk:02d} prefix {prefix!r}"
    assert all(t.startswith("Teraz ") for _, t in PACK[band_block[now_band]])


def test_manoeuvre_indices_match_pack_texts():
    src = _nav_source()
    man_index = {m: int(v) for m, v in re.findall(r"case Maneuver\.(\w+): return (\d+);", src)}
    assert [man_index[m] for m in MANEUVER_ORDER] == list(range(1, 9))
    # Same manoeuvre sentence (same suffix) at every distance band, only the prefix differs.
    man_text = {n: PACK_MAP[(1, n)][len("Teraz "):] for n in range(1, 9)}
    assert len(set(man_text.values())) == 8, "manoeuvre sentences must differ per index"
    for blk, prefix in BAND_PREFIX.items():
        if blk == 1:
            continue
        for n in range(1, 9):
            assert PACK_MAP[(blk, n)] == f"{prefix} {man_text[n]}", f"B{blk:02d}#{n}"
    # Km variants: base index 1..5, +5 for 2 km; suffix equals the plain manoeuvre sentence.
    km_base = {m: int(v) for m, v in re.findall(r"m == Maneuver\.(\w+) \? (\d+)", src)}
    assert [km_base[m] for m in KM_ORDER] == [1, 2, 3, 4, 5]
    for n, m in enumerate(KM_ORDER, 1):
        assert PACK_MAP[(6, n)] == f"Za kilometr {man_text[man_index[m]]}"
        assert PACK_MAP[(6, n + 5)] == f"Za dwa kilometry {man_text[man_index[m]]}"


def test_street_ring_then_lane_mappings_match_pack_texts():
    src = _nav_source()
    streets = re.findall(r'case "([^"]+)": return new VoiceClip\((\d+), (\d+)\);', _body(src, "public static VoiceClip StreetClip"))
    assert len(streets) == len(STREET_TEXT) == 23
    for name, blk, idx in streets:
        assert PACK_MAP[(int(blk), int(idx))] == STREET_TEXT[name], f"{name} -> B{blk}#{idx}"
    # Nominative ring names (B15): pack text is the full ring name + ".".
    rings = re.findall(r'StartsWith\("([^"]+)", System\.StringComparison\.Ordinal\)\) return new VoiceClip\(15, (\d+)\)',
                       _body(src, "public static VoiceClip RoundaboutNominativeClip"))
    for name, idx in rings:
        assert PACK_MAP[(15, int(idx))] == f"{name}.", f"B15#{idx} for {name!r}"
    # Dative ring names (B14, unused since ADR 0329): short form of the same ring.
    rings14 = re.findall(r'StartsWith\("([^"]+)", System\.StringComparison\.Ordinal\)\) return new VoiceClip\(14, (\d+)\)',
                         _body(src, "public static VoiceClip RoundaboutNameClip"))
    for name, idx in rings14:
        text = PACK_MAP[(14, int(idx))]
        assert text.startswith("na rondzie ") and name.split()[-1] in text, f"B14#{idx} for {name!r}"
    # "a następnie" block: index per following manoeuvre, all start with the connector.
    then = dict((m, int(i)) for m, i in re.findall(r"case Maneuver\.(\w+): return new VoiceClip\(8, (\d+)\);",
                                                  _body(src, "public static VoiceClip ThenClip")))
    assert then == {"Right": 1, "Left": 2, "SlightRight": 3, "SlightLeft": 4, "Roundabout": 5, "UTurn": 6, "Arrive": 7}
    assert all(t.startswith("a następnie ") for _, t in PACK[8])
    # Lane guidance B09 #1..#5.
    assert [i for i, _ in PACK[9]] == [1, 2, 3, 4, 5]
    assert all(t.startswith(("Trzymaj się ", "Jedź ")) for _, t in PACK[9])
    # Roundabout exits B07 #1..#7: ordinals in order, then turn round, then straight.
    exits = [t for _, t in PACK[7]]
    assert [t for t in exits[:5]] == [f"Na rondzie zjedź {w} zjazdem." for w in
                                      ["pierwszym", "drugim", "trzecim", "czwartym", "piątym"]]
    assert exits[5] == "Na rondzie zawróć." and exits[6] == "Na rondzie jedź prosto."
    # Continue / Arrive.
    assert PACK_MAP[(10, 5)] == "Jedź prosto." and PACK_MAP[(10, 11)] == "Jesteś u celu."
