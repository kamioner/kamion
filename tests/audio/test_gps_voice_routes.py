"""Route-level completeness of the GPS voice bank (audyt Astry pkt 15, task mistral-bank-glosu-s25).

No Unity, no new recordings (D96). For every accepted cargo offer (surveyAccepted=true) in
`game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json` the route is planned leg by leg over the
built per-tile KRTG graphs at the authored seam joins (tools/audio/gps/route_clips.py), manoeuvres are
classified like RoutePlanner.BuildManeuvers, and the clip set NavVoice.PlanBand can order on that route
(all distance bands = superset over speeds) is diffed against the voice bank (gps_manifest.json + WAVs on disk).

The five accepted offers cover both directions where a return offer exists (jezewo-materialy/jezewo-powrot,
etap2-tam/etap2-powrot); dw669-palety is a one-way offer. Equality of these offline routes with the in-game
planner is UNVERIFIED - the check is conservative, so a pass means: every clip the game can order on the
route exists in the bank.
"""
import hashlib
import json
from pathlib import Path

from tools.audio.gps import route_clips as rc

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "game/Assets/_Project/Audio/Voice/gps_manifest.json"
VOICE_DIR = ROOT / "game/Assets/_Project/Audio/Voice"

EXPECTED_ACCEPTED = ["dw669-palety", "jezewo-materialy", "jezewo-powrot", "etap2-tam", "etap2-powrot"]


def test_exactly_five_accepted_offers():
    trips = rc.accepted_trips()
    assert [t["id"] for t in trips] == EXPECTED_ACCEPTED


def test_every_route_clip_is_in_the_bank():
    bank = rc.bank()
    assert not bank["wav_bad"], f"bank WAVs broken: {bank['wav_bad']}"
    cache: dict = {}
    for trip in rc.accepted_trips():
        req, report = rc.route_required_clips(trip, cache)
        missing = sorted(req - bank["manifest_keys"])
        assert not missing, (
            f"{trip['id']}: clips required on the route but missing from the bank: "
            f"{sorted(f'GPS_B{b:02d}_{i:02d}' for b, i in missing)}")


def test_required_clips_have_matching_wav_on_disk():
    manifest = {f"GPS_B{c['block']:02d}_{c['index']:02d}": c
                for c in json.loads(MANIFEST.read_text(encoding="utf-8"))["clips"]}
    cache: dict = {}
    for trip in rc.accepted_trips():
        req, _ = rc.route_required_clips(trip, cache)
        for b, i in req:
            key = f"GPS_B{b:02d}_{i:02d}"
            clip = manifest[key]
            wav = VOICE_DIR / clip["file"]
            assert wav.is_file(), f"{trip['id']}: missing WAV {wav}"
            data = wav.read_bytes()
            assert data[:4] == b"RIFF" and data[8:12] == b"WAVE" and len(data) > 1000, key
            assert hashlib.sha256(data).hexdigest() == clip["sha256"].lower(), f"{key}: SHA-256 mismatch"


def test_route_street_and_ring_names_are_covered_or_listed():
    """Names on the routes either map to a pack clip (then it must be in the bank) or are reported as
    "no pack clip" - the GPS stays silent about them by design (StreetClip (0,0)), not a bank gap."""
    bank = rc.bank()
    cache: dict = {}
    named = 0
    for trip in rc.accepted_trips():
        _, report = rc.route_required_clips(trip, cache)
        for name in report["street_names"]:
            clip = rc.street_clip(name)
            if clip is not None:
                named += 1
                assert clip in bank["manifest_keys"], f"{trip['id']}: {name} -> {clip} not in bank"

        for ring in report["ring_names"]:
            clip = rc.ring_clip(ring)
            if clip is not None:
                named += 1
                assert clip in bank["manifest_keys"], f"{trip['id']}: {ring} -> {clip} not in bank"
    assert named > 0, "no route name mapped to a pack clip - the name pipeline looks broken"
