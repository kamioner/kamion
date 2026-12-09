"""Open reference sources (D43, ADR 0066): mocked HTTP, no network, no keys.

Run: uv run --project tools/refs pytest tests/refs -q
"""

from __future__ import annotations

import hashlib
import io
import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "refs"))

import bialystok_open_data as bod  # noqa: E402
import gugik_ortho as go  # noqa: E402
import open_sources as osrc  # noqa: E402
import refs_common as rc  # noqa: E402
import summarize as summary  # noqa: E402


def jpg_bytes(color=(90, 120, 90)):
    from PIL import Image
    b = io.BytesIO()
    Image.new("RGB", (64, 48), color).save(b, "JPEG")
    return b.getvalue()


class Resp:
    def __init__(self, status=200, body=None, content=b"", headers=None):
        self.status_code, self._body, self.content, self.headers = status, body, content, headers or {}

    def json(self):
        return self._body


class Session:
    """Routes by URL substring: handlers return a Resp or a JSON-able body."""

    def __init__(self, routes):
        self.routes, self.calls = routes, []

    def _route(self, method, url, params, data, headers):
        self.calls.append((method, url, params, data, dict(headers or {})))
        for key, h in self.routes:
            if key in url:
                r = h(params, data) if callable(h) else h
                return r if isinstance(r, Resp) else Resp(200, r)
        return Resp(404)

    def get(self, url, params=None, headers=None, timeout=None):
        return self._route("GET", url, params, None, headers)

    def post(self, url, data=None, headers=None, timeout=None):
        return self._route("POST", url, None, data, headers)


def http_for(routes, tmp_path, retries=2):
    return rc.Http(cache_dir=tmp_path / "cache", session=Session(routes), sleep=lambda s: None, min_interval=0, retries=retries)


POINT = {"nr": 7, "type": "kadr gate3", "place": "test", "lat": 53.1545, "lon": 23.1702, "s_m": 0, "azimuth": 209.0}


# ---------------------------------------------------------------- licence policy / route

@pytest.mark.parametrize("text,key", [
    ("CC0 1.0", "cc0"), ("CC0", "cc0"), ("Public domain", "pdm"), ("pdm", "pdm"), ("PD-self", "pdm"),
    ("CC BY 4.0", "by"), ("by", "by"), ("CC-BY-4.0", "by"), ("CC BY-SA 4.0", "by-sa"), ("CC-BY-SA-4.0", "by-sa"),
    ("by-sa", "by-sa"), ("CC BY-NC 2.0", None), ("by-nc-sa", None), ("CC BY-ND 4.0", None), ("by-nd", None),
    ("All rights reserved", None), ("", None), (None, None), ("restricted Personality rights", None),
])
def test_normalize_license(text, key):
    assert rc.normalize_license(text) == key


def test_usage_classes():
    assert rc.usage_class("cc0") == rc.usage_class("by") == "texture_ok"
    assert rc.usage_class("by-sa").startswith("reference_only")
    assert rc.usage_class(None) == "rejected"


@pytest.mark.parametrize("text", [
    "CC BY pending review", "not CC0", "Public domain?", "CC BY-SA 4.0 / CC BY 4.0",
    "CC BY", "CC BY-SA", "CC BY 4.", "CC BY 9.0", "CC0 1.0 or later",
])
def test_ambiguous_license_requires_review(text):
    assert rc.usage_class(rc.normalize_license(text)) == "license_review_required"


def test_old_manifest_qualifications_are_rechecked(tmp_path):
    path = tmp_path / "manifest.jsonl"
    entries = {
        cid: {"id": cid, "license": label, "license_key": "by", "usage": "texture_ok"}
        for cid, label in [
            ("valid", "CC BY 4.0"),
            ("pending", "CC BY pending review"),
            ("restricted", "CC BY-NC 4.0"),
            ("conflicting", "CC BY-SA 4.0"),
        ]
    }
    rc.write_manifest(path, entries)
    original = path.read_bytes()

    loaded = rc.load_manifest(path)

    assert loaded["valid"] == entries["valid"]
    assert loaded["pending"]["license"] == entries["pending"]["license"]
    for cid in ("pending", "conflicting"):
        assert loaded[cid]["license_key"] == loaded[cid]["usage"] == "license_review_required"
    assert loaded["restricted"]["usage"] == "rejected"
    assert path.read_bytes() == original


def test_photo_list_parses_55_shots_in_route_order():
    pts = rc.parse_photo_list()
    assert len(pts) == 55
    assert [p["nr"] for p in pts] == list(range(1, 56))
    assert all(53.1 < p["lat"] < 53.2 and 23.1 < p["lon"] < 23.2 for p in pts)
    assert [p["s_m"] for p in pts] == sorted(p["s_m"] for p in pts)


@pytest.mark.parametrize(("extra_color", "extra_sha256", "shared_shot_count"), [
    ((90, 120, 90), "b" * 64, 1),
    ((40, 50, 60), "a" * 64, 2),
])
def test_summary_counts_unique_images_for_active_shots(
    tmp_path, monkeypatch, capsys, extra_color, extra_sha256, shared_shot_count,
):
    photo_list = tmp_path / "PHOTO-LIST.md"
    photo_list.write_text(
        "| 4 | test | A<br>`53.15, 23.17` (s=0 m) | azymut 90 |\n"
        "| 101 | test | B<br>`53.16, 23.18` (s=1 m) | azymut 90 |\n"
        "| 102 | test | B<br>`53.16, 23.18` (s=1 m) | azymut 90 |\n"
        "| 103 | test | C<br>`53.17, 23.19` (s=2 m) | azymut 90 |\n",
        encoding="utf-8",
    )
    points = rc.parse_photo_list(photo_list)
    monkeypatch.setattr(rc, "parse_photo_list", lambda: points)
    raw_root = tmp_path / "raw"
    manifest = raw_root / "commons" / "manifest.jsonl"
    rc.write_manifest(manifest, {
        "shared": {"id": "shared", "file": "shared.jpg", "shots": [4, 4, 88, 101],
                   "license_key": "cc0", "author": "A", "sha256": "a" * 64},
        "extra": {"id": "extra", "file": "extra.jpg", "shots": [101, 102],
                  "license_key": "cc0", "author": "A", "sha256": extra_sha256},
        "historical": {"id": "historical", "file": "old.jpg", "shots": [88], "license_key": "by", "author": "B"},
    })
    original = manifest.read_bytes()
    rc.write_manifest(raw_root / "panoramax" / "manifest.jsonl", {
        "one": {"id": "one", "file": "one.jpg", "shots": [101], "license_key": "by", "author": "C"},
    })
    for relative_path in ("commons/shared.jpg", "commons/old.jpg", "panoramax/one.jpg"):
        (raw_root / relative_path).write_bytes(jpg_bytes())
    (raw_root / "commons/extra.jpg").write_bytes(jpg_bytes(extra_color))
    summarize = summary.summarize
    monkeypatch.setattr(summary, "summarize", lambda: summarize(raw_root))
    monkeypatch.setattr(rc, "ART_ROOT", tmp_path)

    summary.main([])

    report = json.loads((tmp_path / "open_sources_coverage.json").read_text(encoding="utf-8"))
    assert report["summary"]["commons"] == {
        "count": 3, "licenses": {"cc0": 2, "by": 1}, "authors": 2, "shots_with_images": [4, 101, 102],
        "image_issues": [],
    }
    assert report["per_shot"] == {
        "4": {"commons": 1}, "101": {"commons": shared_shot_count, "panoramax": 1},
        "102": {"commons": 1}, "103": {},
    }
    for source, stats in report["summary"].items():
        assert stats["shots_with_images"] == [
            int(nr) for nr, counts in report["per_shot"].items() if source in counts
        ]
    assert report["no_street_or_commons"] == [103]
    assert "shots 3/4" in capsys.readouterr().out
    assert manifest.read_bytes() == original


@pytest.mark.parametrize(("damage", "extra_photo", "reason"), [
    ("missing", False, "missing_file"),
    ("short_header", False, "unreadable_image"),
    ("short_pixels", False, "unreadable_image"),
    ("missing", True, "missing_file"),
])
def test_summary_coverage_uses_readable_images(tmp_path, monkeypatch, capsys, damage, extra_photo, reason):
    from PIL import Image

    raw_root = tmp_path / "raw"
    commons = raw_root / "commons"
    entries = {
        "4": {"id": "4", "file": "foto-4.jpg", "shots": [4], "license_key": "cc0"},
        "33": {"id": "33", "file": "foto-33.jpg", "shots": [33], "license_key": "cc0"},
    }
    if extra_photo:
        entries["extra"] = {"id": "extra", "file": "extra.jpg", "shots": [4], "license_key": "cc0"}
    manifest = commons / "manifest.jsonl"
    rc.write_manifest(manifest, entries)
    original = manifest.read_bytes()
    for entry in entries.values():
        (commons / entry["file"]).write_bytes(jpg_bytes())
    damaged = commons / "foto-4.jpg"
    if damage == "missing":
        damaged.unlink()
    elif damage == "short_header":
        damaged.write_bytes(jpg_bytes()[:24])
    else:
        damaged.write_bytes(jpg_bytes()[:-16])
        with Image.open(damaged) as image:
            with pytest.raises(OSError):
                image.load()

    city = raw_root / "bialystok-open-data"
    city_manifest = city / "manifest.jsonl"
    rc.write_manifest(city_manifest, {
        "parki": {"id": "parki", "file": "parki.geojson", "author": "Miasto", "license_key": "unspecified"},
    })
    (city / "parki.geojson").write_text('{"type":"FeatureCollection","features":[]}', encoding="utf-8")
    city_original = city_manifest.read_bytes()
    summarize = summary.summarize
    monkeypatch.setattr(summary, "summarize", lambda: summarize(raw_root))
    monkeypatch.setattr(rc, "ART_ROOT", tmp_path)

    summary.main([])

    report = json.loads((tmp_path / "open_sources_coverage.json").read_text(encoding="utf-8"))
    commons_stats = report["summary"]["commons"]
    assert commons_stats["count"] == len(entries)
    assert commons_stats["shots_with_images"] == ([4, 33] if extra_photo else [33])
    assert commons_stats["image_issues"] == [{"id": "4", "file": "foto-4.jpg", "reason": reason}]
    assert report["per_shot"]["33"] == {"commons": 1}
    assert report["per_shot"]["4"] == ({"commons": 1} if extra_photo else {})
    assert (4 in report["no_street_or_commons"]) == (not extra_photo)
    assert len(report["per_shot"]) == 55
    assert report["summary"]["bialystok-open-data"] == {
        "count": 1, "licenses": {"unspecified": 1}, "authors": 1, "shots_with_images": [], "image_issues": [],
    }
    assert f"[commons] file 'foto-4.jpg' (id 4): {reason}" in capsys.readouterr().err
    assert manifest.read_bytes() == original
    assert city_manifest.read_bytes() == city_original


def test_weak_shots(tmp_path):
    f = tmp_path / "coverage.json"
    assert rc.weak_shots(tmp_path / "none.json") is None
    f.write_text(json.dumps({"1": "DOBRE", "2": "SŁABE", "3": "BRAK"}), encoding="utf-8")
    assert rc.weak_shots(f) == {2, 3}
    f.write_text(json.dumps([{"nr": 4, "status": "brak"}, {"nr": 5, "status": "OK"}]), encoding="utf-8")
    assert rc.weak_shots(f) == {4}


# ---------------------------------------------------------------- HTTP client

def test_http_retries_429_and_caches(tmp_path):
    n = {"c": 0}

    def h(params, data):
        n["c"] += 1
        return Resp(429, headers={"Retry-After": "1"}) if n["c"] == 1 else {"ok": True}

    http = http_for([("x.test", h)], tmp_path)
    assert http.get_json("https://x.test/a", {"q": 1}) == {"ok": True}
    assert n["c"] == 2
    assert http.get_json("https://x.test/a", {"q": 1}) == {"ok": True}  # cached
    assert n["c"] == 2


def test_http_gives_up_after_retries(tmp_path):
    http = http_for([("x.test", Resp(503))], tmp_path, retries=1)
    with pytest.raises(rc.SourceError):
        http.get_json("https://x.test/a")
    assert http.requests_made == 2


def test_http_retries_network_error_then_gives_up(tmp_path):
    n = {"c": 0}

    def h(params, data):
        n["c"] += 1
        if n["c"] == 1:
            raise ConnectionResetError("reset")
        return {"ok": True}

    http = http_for([("x.test", h)], tmp_path)
    assert http.get_json("https://x.test/a") == {"ok": True}
    assert n["c"] == 2

    def always(params, data):
        raise TimeoutError("slow")

    http = http_for([("y.test", always)], tmp_path, retries=1)
    with pytest.raises(rc.SourceError):
        http.get_json("https://y.test/a")
    assert http.requests_made == 2


def test_http_does_not_swallow_programming_errors(tmp_path):
    def h(params, data):
        raise ValueError("bug")

    with pytest.raises(ValueError):
        http_for([("x.test", h)], tmp_path).get_json("https://x.test/a")


# ---------------------------------------------------------------- KartaView

KV1 = {"currentPageItems": [
    {"id": "11", "sequence_id": "5", "sequence_index": "3", "lat": "53.15451", "lng": "23.17021", "heading": "205.0",
     "name": "storage13/files/photo/2021/6/24/proc/a.jpg", "shot_date": "2021-06-23 10:33:51.000", "username": "alice", "projection": "PLANE"},
    {"id": "12", "sequence_id": "5", "sequence_index": "4", "lat": "53.15452", "lng": "23.17022", "heading": "30.0",
     "name": "storage13/files/photo/2021/6/24/proc/b.jpg", "shot_date": "2021-06-23", "username": "bob", "projection": "PLANE"},
    {"id": "13", "sequence_id": "5", "sequence_index": "5", "lat": "53.15450", "lng": "23.17020", "heading": "205.0",
     "name": "storage13/files/photo/2021/6/24/proc/c.jpg", "projection": "SPHERE"},
]}


def test_kartaview_v1_parses_and_filters(tmp_path):
    http = http_for([("1.0/list/nearby-photos", KV1)], tmp_path)
    c = osrc.kartaview_v1_candidates(POINT, http)
    assert [x["id"] for x in c] == ["kv11", "kv12"]  # spherical dropped
    assert c[0]["file_url"] == "https://storage13.openstreetcam.org/files/photo/2021/6/24/proc/a.jpg"
    assert c[0]["author"] == "alice" and c[0]["date"] == "2021-06-23"


def test_kartaview_pipeline_manifest_and_idempotent(tmp_path):
    img = jpg_bytes()
    routes = [("1.0/list/nearby-photos", KV1), ("2.0/photo", {"result": {"data": []}}),
              ("openstreetcam.org/files", Resp(200, content=img))]
    http = http_for(routes, tmp_path)
    out = tmp_path / "raw"
    e, st = rc.fetch_for_points("kartaview", [POINT], osrc.kartaview_all, http, out, per_point=4, azimuth_tol=40)
    assert set(e) == {"kv11"}  # heading 30 deg is > 40 deg from azimuth 209
    m = e["kv11"]
    assert m["sha256"] == hashlib.sha256(img).hexdigest()
    assert m["license_key"] == "by-sa" and m["usage"].startswith("reference_only")
    assert m["author"] == "alice" and m["page_url"].startswith("https://kartaview.org/details/")
    assert m["shots"] == [7] and (out / "kv11.jpg").read_bytes() == img
    first = (out / "manifest.jsonl").read_bytes()
    _, st2 = rc.fetch_for_points("kartaview", [POINT], osrc.kartaview_all, http, out, per_point=4, azimuth_tol=40)
    assert st2["downloaded"] == 0 and (out / "manifest.jsonl").read_bytes() == first


def test_download_404_is_skipped_not_fatal(tmp_path):
    routes = [("1.0/list/nearby-photos", KV1), ("2.0/photo", {"result": {"data": []}}), ("openstreetcam.org/files", Resp(404))]
    e, st = rc.fetch_for_points("kartaview", [POINT], osrc.kartaview_all, http_for(routes, tmp_path), tmp_path / "raw")
    assert e == {} and st["failed"] == 2


# ---------------------------------------------------------------- Panoramax

def px_feature(fid, lic, az=209):
    return {"id": fid, "geometry": {"type": "Point", "coordinates": [23.1702, 53.1545]}, "properties": {
        "license": lic, "datetime": "2019-08-15T15:32:28+00:00", "view:azimuth": az},
        "links": [{"rel": "license", "href": "https://creativecommons.org/licenses/by-sa/4.0/"},
                  {"rel": "via", "href": "https://panoramax.openstreetmap.fr"}],
        "providers": [{"name": "stanton", "roles": ["producer"]}],
        "assets": {"sd": {"href": f"https://px.test/{fid}/sd.jpg"}}}


def test_panoramax_license_per_feature(tmp_path, capsys):
    img = jpg_bytes()
    features = [
        px_feature("a", "CC-BY-SA-4.0"),
        px_feature("b", "CC-BY-NC-4.0"),
        px_feature("c", "CC BY pending review"),
    ]
    routes = [("api.panoramax.xyz/api/search", {"features": features}),
              ("px.test", Resp(200, content=img))]
    http = http_for(routes, tmp_path)
    e, st = rc.fetch_for_points("panoramax", [POINT], osrc.panoramax_candidates, http, tmp_path / "raw")
    assert set(e) == {"pxa"} and st["rejected_license"] == 2
    assert e["pxa"]["usage"] == "reference_only_owner_decision_for_pixels"
    assert e["pxa"]["author"] == "stanton" and "panoramax.openstreetmap.fr" in e["pxa"]["page_url"]
    assert http.requests_made == 2  # search and one permitted photo
    assert "skip 'pxc': license_review_required" in capsys.readouterr().out


# ---------------------------------------------------------------- Commons

def commons_routes(img):
    geos = {"query": {"geosearch": [
        {"pageid": 1, "title": "File:Good.jpg", "lat": 53.1546, "lon": 23.1703},
        {"pageid": 2, "title": "File:NC.jpg", "lat": 53.1547, "lon": 23.1703},
        {"pageid": 3, "title": "File:PD.jpg", "lat": 53.1548, "lon": 23.1703}]}}

    def ii(lic, artist, url="https://upload.test/x.jpg"):
        return {"mime": "image/jpeg", "url": url, "thumburl": url, "descriptionurl": "https://commons.test/wiki/File:x",
                "extmetadata": {"LicenseShortName": {"value": lic}, "Artist": {"value": f'<a href="u">{artist}</a>'},
                                "DateTimeOriginal": {"value": "2020-11-05 16:13:05"}}}

    info = {"query": {"pages": {
        "1": {"title": "File:Good.jpg", "imageinfo": [ii("CC BY-SA 4.0", "Rakoon")]},
        "2": {"title": "File:NC.jpg", "imageinfo": [ii("CC BY-NC 2.0", "Eve")]},
        "3": {"title": "File:PD.jpg", "imageinfo": [ii("Public domain", "John Harvey")]}}}}

    def api(params, data):
        return geos if params.get("list") == "geosearch" else info

    return [("commons.wikimedia.org/w/api.php", api), ("upload.test", Resp(200, content=img))]


def test_commons_geosearch_extmetadata_and_licence_gate(tmp_path):
    img = jpg_bytes()
    e, st = rc.fetch_for_points("commons", [POINT], osrc.commons_candidates, http_for(commons_routes(img), tmp_path), tmp_path / "raw")
    assert set(e) == {"cm1", "cm3"} and st["rejected_license"] == 1
    assert e["cm1"]["author"] == "Rakoon" and e["cm1"]["captured_at"] == "2020-11-05"  # HTML stripped
    assert e["cm1"]["usage"].startswith("reference_only") and e["cm3"]["usage"] == "texture_ok"
    assert e["cm1"]["sha256"] == hashlib.sha256(img).hexdigest()


def test_commons_category_missing_reports_not_exists(tmp_path):
    routes = [("commons.wikimedia.org/w/api.php", {"query": {}})]
    ok, c = osrc.commons_category_candidates(http_for(routes, tmp_path), "Nope")
    assert ok is False and c == []


class CommonsCategories:
    titles = {101: "File:Park Ł detal.jpg", 102: "File:Park Ś detal.jpg"}
    images = {101: jpg_bytes((41, 111, 150)), 102: jpg_bytes((182, 132, 57))}

    def __init__(self, categories, geosearch=(), missing_ids=False, license_102="CC BY 4.0"):
        self.categories = categories
        self.geosearch = geosearch
        self.missing_ids = missing_ids
        self.license_102 = license_102
        self.downloads = []
        self.requests_made = 0

    def get_json(self, url, params):
        assert url == osrc.CM_API
        self.requests_made += 1
        if params.get("prop") == "imageinfo":
            pages = {
                pid: {"title": title, "imageinfo": [{
                    "mime": "image/jpeg",
                    "url": f"https://upload.test/{pid}.jpg",
                    "descriptionurl": f"https://commons.test/wiki/{pid}",
                    "extmetadata": {
                        "LicenseShortName": {"value": self.license_102 if pid == 102 else "CC BY 4.0"},
                        "Artist": {"value": f"Autor {pid}"},
                    },
                }]}
                for pid, title in self.titles.items() if title in params["titles"].split("|")
            }
            return {"query": {"pages": pages}}
        search = params["list"]
        ids = self.geosearch if search == "geosearch" else self.categories[params["cmtitle"]]
        hits = [{"title": self.titles[pid]} | ({} if self.missing_ids else {"pageid": pid}) for pid in ids]
        return {"query": {search: hits}}

    def download(self, url, dest):
        self.downloads.append(url)
        image = self.images[int(Path(url).stem)]
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(image)
        return hashlib.sha256(image).hexdigest(), len(image)

    def run(self, path, points=(), *options):
        args = osrc.build_parser().parse_args([
            "--source", "commons", "--categories", "--category",
            *(category.removeprefix("Category:") for category in self.categories),
            "--out", str(path / "raw"), "--art", str(path / "art"), *options,
        ])
        entries = osrc.run(args, http=self, points=points)
        assert entries == rc.load_manifest(path / "raw/manifest.jsonl")
        return entries


@pytest.mark.parametrize("ids", [(101, 102), (102, 101)])
def test_commons_category_collision_keeps_both_files_and_metadata(tmp_path, ids):
    http = CommonsCategories({"Category:Park": ids})
    entries = http.run(tmp_path)
    assert set(entries) == {"cm101", "cm102"}
    for pid in ids:
        entry = entries[f"cm{pid}"]
        assert entry["author"] == f"Autor {pid}"
        assert entry["page_url"] == f"https://commons.test/wiki/{pid}"
        assert entry["file_url"] == f"https://upload.test/{pid}.jpg"
        assert entry["sha256"] == hashlib.sha256(http.images[pid]).hexdigest()
        assert (tmp_path / "raw" / entry["file"]).read_bytes() == http.images[pid]
    assert len({entry["sha256"] for entry in entries.values()}) == 2
    assert http.downloads == [f"https://upload.test/{pid}.jpg" for pid in ids]


@pytest.mark.parametrize("from_geosearch", [False, True])
def test_commons_combines_shots_across_categories_and_geosearch_on_rerun(tmp_path, from_geosearch):
    geosearch = (101,) if from_geosearch else ()
    points = [POINT] if from_geosearch else []
    categories = {"Category:Park": (101, 101, 102), "Category:Ulica": (101,)}
    http = CommonsCategories(categories, geosearch, license_102="CC BY pending review")
    entries = http.run(tmp_path, points, "--max", "1")
    assert set(entries) == {"cm101"}
    assert entries["cm101"]["shots"] == ([7, 100, 101] if from_geosearch else [100, 101])
    assert len(list((tmp_path / "raw").glob("*.jpg"))) == 1
    assert http.downloads == ["https://upload.test/101.jpg"]

    retry = CommonsCategories(categories, geosearch, license_102="CC BY pending review")
    assert retry.run(tmp_path, points, "--max", "1") == entries
    assert retry.downloads == []


def test_commons_upgrades_legacy_key_without_using_it_for_the_colliding_title(tmp_path):
    http = CommonsCategories({"Category:Park": (102, 101)})
    _, imageinfos = osrc.commons_category_candidates(http, "Park")
    original = next(c for c in imageinfos if c["id"] == "cm101")
    legacy_id = "cm" + rc.safe_name(original["title"])
    original.update(id=legacy_id, file=legacy_id + ".jpg")
    raw = tmp_path / "raw"
    sha, size = http.download(original["file_url"], raw / original["file"])
    old_entry = rc.make_entry("commons", original, "by", sha, size, {105})
    rc.write_manifest(raw / "manifest.jsonl", {legacy_id: old_entry})
    http.downloads.clear()

    entries = http.run(tmp_path)
    assert http.downloads == ["https://upload.test/102.jpg"]
    assert set(entries) == {"cm101", "cm102"}
    assert entries["cm101"] == dict(old_entry, id="cm101", shots=[100, 105])
    assert entries["cm102"]["author"] == "Autor 102"
    assert (raw / entries["cm101"]["file"]).read_bytes() == http.images[101]
    assert len(list(raw.glob("*.jpg"))) == 2
    http.downloads.clear()
    assert http.run(tmp_path) == entries
    assert http.downloads == []


def test_commons_missing_pageids_uses_full_titles_and_reuses_files_when_ids_appear(tmp_path):
    categories = {"Category:Park": (101, 102), "Category:Ulica": (102,)}
    missing = CommonsCategories(categories, missing_ids=True)
    entries = missing.run(tmp_path)
    assert len(entries) == 2 and all(cid.startswith("cm-title-") for cid in entries)
    files = {entry["file"] for entry in entries.values()}
    assert len(files) == len(missing.downloads) == 2

    known = CommonsCategories(categories, geosearch=(102,))
    upgraded = known.run(tmp_path, [POINT])
    assert set(upgraded) == {"cm101", "cm102"}
    assert upgraded["cm102"]["shots"] == [7, 100, 101]
    assert {entry["file"] for entry in upgraded.values()} == files
    assert known.downloads == []
    missing.downloads.clear()
    assert missing.run(tmp_path) == upgraded
    assert missing.downloads == []
    assert len(list((tmp_path / "raw").glob("*.jpg"))) == 2


# ---------------------------------------------------------------- Openverse

def test_openverse_rejects_nc_nd_even_if_server_returns_them(tmp_path, capsys):
    img = jpg_bytes()
    results = [
        {"id": "a", "title": "A", "creator": "x", "license": "by", "license_version": "2.0", "license_url": "u", "url": "https://ov.test/a.jpg", "foreign_landing_url": "p"},
        {"id": "b", "title": "B", "creator": "y", "license": "by-nc", "license_version": "2.0", "license_url": "u", "url": "https://ov.test/b.jpg", "foreign_landing_url": "p"},
        {"id": "c", "title": "C", "creator": "z", "license": "cc0", "license_version": "1.0", "license_url": "u", "url": "https://ov.test/c.jpg", "foreign_landing_url": "p"},
        {"id": "d", "title": "D", "creator": "w", "license": "by-nd", "license_version": "2.0", "license_url": "u", "url": "https://ov.test/d.jpg", "foreign_landing_url": "p"},
        {"id": "e", "license": "by", "url": "https://ov.test/e.jpg"},
    ]
    sess = Session([("api.openverse.org", {"results": results}), ("ov.test", Resp(200, content=img))])
    http = rc.Http(cache_dir=tmp_path / "c", session=sess, sleep=lambda s: None, min_interval=0)
    items = [("Białystok rondo", lambda h: osrc.openverse_candidates_for_query(h, "Białystok rondo"))]
    e, _ = osrc.fetch_text_source("openverse", items, None, http, tmp_path / "raw")
    assert set(e) == {"ova", "ovc"}
    assert e["ova"]["license_key"] == "by" and e["ovc"]["license_key"] == "cc0"
    assert e["ova"]["usage"] == e["ovc"]["usage"] == "texture_ok"
    assert http.requests_made == 3  # search and two permitted photos
    assert "skip 'ove': license_review_required" in capsys.readouterr().out
    assert sess.calls[0][2]["license"] == "cc0,pdm,by,by-sa"  # server-side filter also asks for CC only


# ---------------------------------------------------------------- GUGiK ortho

def test_ortho_bbox_is_epsg2180_and_params(tmp_path):
    bb, (x, y) = go.shot_bbox_2180(23.1702, 53.1545, 160)
    assert 770000 < x < 790000 and 590000 < y < 600000  # region sheets lie at ~777-779k / 595-597k
    assert pytest.approx(bb[2] - bb[0]) == 160 and pytest.approx(bb[3] - bb[1]) == 160
    p = go.wms_params(bb, 640)
    assert p["SRS"] == "EPSG:2180" and p["VERSION"] == "1.1.1" and p["WIDTH"] == 640


def test_ortho_retries_blank_tiles(tmp_path):
    from PIL import Image
    blank = io.BytesIO()
    Image.new("RGB", (32, 32), (255, 255, 255)).save(blank, "PNG")
    good = io.BytesIO()
    Image.new("RGB", (32, 32), (60, 90, 50)).save(good, "PNG")
    seq = [blank.getvalue(), blank.getvalue(), good.getvalue()]

    def h(params, data):
        return Resp(200, content=seq.pop(0) if len(seq) > 1 else seq[0])

    http = http_for([("geoportal.gov.pl", h)], tmp_path)
    e = go.fetch([POINT], http, tmp_path / "raw", log=lambda *_: None)
    assert "ortho7" in e and e["ortho7"]["crs"] == "EPSG:2180" and "Główny Urząd Geodezji" in e["ortho7"]["attribution"]
    assert not go.is_blank(tmp_path / "raw" / "shot_07.png")


# ---------------------------------------------------------------- Białystok open data

def test_bialystok_layers_queried_by_route_bbox(tmp_path):
    fc = {"type": "FeatureCollection", "features": [{"type": "Feature", "properties": {"a": 1}, "geometry": None}]}
    sess = Session([("services6.arcgis.com", fc)])
    http = rc.Http(cache_dir=tmp_path / "c", session=sess, sleep=lambda s: None, min_interval=0)
    e = bod.fetch([POINT, dict(POINT, nr=8, lon=23.18, lat=53.16)], http, tmp_path / "raw", log=lambda *_: None)
    assert len(e) == len(bod.LAYERS) and e["parki"]["feature_count"] == 1
    assert e["parki"]["license_key"] == "unspecified" and "LEGAL_REVIEW_REQUIRED" in e["parki"]["license"]
    params = sess.calls[0][2]
    assert params["inSR"] == 4326 and params["f"] == "geojson"
    x0, y0, x1, y1 = (float(v) for v in params["geometry"].split(","))
    assert x0 < 23.1702 and x1 > 23.18 and y0 < 53.1545 and y1 > 53.16
    # idempotent bytes
    before = (tmp_path / "raw" / "parki.geojson").read_bytes()
    bod.fetch([POINT, dict(POINT, nr=8, lon=23.18, lat=53.16)], http, tmp_path / "raw", log=lambda *_: None)
    assert (tmp_path / "raw" / "parki.geojson").read_bytes() == before


def test_montage_is_made_from_manifest(tmp_path):
    raw = tmp_path / "raw"
    raw.mkdir()
    (raw / "a.jpg").write_bytes(jpg_bytes())
    ent = {"a": {"id": "a", "file": "a.jpg", "shots": [7], "license": "CC BY-SA 4.0", "author": "x", "captured_at": "2020-01-01"}}
    assert rc.montages_for("test", [POINT], ent, raw, tmp_path / "art") == 1
    assert (tmp_path / "art" / "shot_07.jpg").stat().st_size > 0
