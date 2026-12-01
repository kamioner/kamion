"""Search Wikimedia Commons (geosearch + text search) for free-licensed reference photos of stages 4-6 landmarks."""
import json
import re
import sys
import time
import urllib.parse
import urllib.request
from pathlib import Path

OUT = Path(__file__).resolve().parent
API = "https://commons.wikimedia.org/w/api.php"
UA = "kamion-landmarks-research/1.0 (https://commons.wikimedia.org; educational-gis-research) python-urllib/3"
OK_LIC = re.compile(r"^(cc0|pd|public domain|cc[ -]by([ -]sa)?([ -][0-9.]+)?)", re.I)

SITES = {
    "suprasl_monaster": {
        "latlon": (53.21091, 23.33719),
        "geo_radius": 450,
        "queries": ["Supraśl monaster", "Supraśl cerkiew Zwiastowania", "Supraśl dzwonnica", "Supraśl klasztor"],
    },
    "suprasl_most": {
        "latlon": (53.21499, 23.33774),
        "geo_radius": 1200,
        "queries": ["Supraśl Piłsudskiego most", "Podlaskie - Supraśl - Supraśl", "Supraśl rzeka most"],
    },
    "suprasl_wiadukt": {
        "latlon": (53.19434, 23.29733),
        "geo_radius": 1800,
        "queries": ["Ogrodniczki DW676", "Supraśl wiadukt", "Pilnica Krasne"],
    },
    "suprasl_trojcy_palac": {
        "latlon": (53.20630, 23.33900),
        "geo_radius": 450,
        "queries": ["Supraśl Kościół Świętej Trójcy", "Pałac Buchholtza Supraśl"],
    },
    "korycin_kosciol": {
        "latlon": (53.44085, 23.09632),
        "geo_radius": 500,
        "queries": ["Korycin kościół", "Korycin Krzyża Świętego", "Korycin church"],
    },
    "korycin_rynek": {
        "latlon": (53.44459, 23.09090),
        "geo_radius": 550,
        "queries": ["Korycin rynek", "Korycin pomnik", "Korycin Jan Nepomucen", "Korycin Urząd Gminy"],
    },
    "goniadz_kosciol": {
        "latlon": (53.48651, 22.73551),
        "geo_radius": 700,
        "queries": ["Goniądz kościół", "Goniądz Świętej Agnieszki", "Goniądz Biebrza most"],
    },
    "suchowola_centrum": {
        "latlon": (53.57810, 23.10670),
        "geo_radius": 700,
        "queries": ["Suchowola środek Europy", "Suchowola łuk papieski", "Suchowola kościół", "Suchowola rynek"],
    },
}


def api_get(params):
    url = API + "?" + urllib.parse.urlencode(params)
    for attempt in range(3):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=15) as r:
                return json.loads(r.read().decode("utf-8"))
        except urllib.error.HTTPError as e:
            if e.code == 429 and attempt < 2:
                time.sleep(2.5 * (attempt + 1))
                continue
            raise


def clean_html(s):
    return re.sub(r"<[^>]+>", "", s or "").strip()


cand_path = OUT / "commons_candidates.json"
results = json.loads(cand_path.read_text("utf-8")) if cand_path.exists() else {}

sel = sys.argv[1:] if len(sys.argv) > 1 else list(SITES.keys())
for site in sel:
    cfg = SITES[site]
    lat, lon = cfg["latlon"]
    print(f"\n=== {site} (lat={lat:.5f}, lon={lon:.5f}) ===", flush=True)
    pages_by_id = {}

    try:
        gs = api_get({
            "action": "query", "format": "json", "list": "geosearch",
            "gscoord": f"{lat:.5f}|{lon:.5f}", "gsradius": cfg["geo_radius"],
            "gsnamespace": 6, "gslimit": 50,
        })
        geo_ids = [str(item["pageid"]) for item in gs.get("query", {}).get("geosearch", [])]
        geo_dist = {str(item["pageid"]): item["dist"] for item in gs.get("query", {}).get("geosearch", [])}
        print(f"  Geosearch hits: {len(geo_ids)}", flush=True)
        if geo_ids:
            for i in range(0, len(geo_ids), 25):
                chunk = "|".join(geo_ids[i:i + 25])
                info = api_get({
                    "action": "query", "format": "json", "pageids": chunk,
                    "prop": "imageinfo", "iiprop": "url|extmetadata|size|mime", "iiurlwidth": 960,
                })
                for pid, p in info.get("query", {}).get("pages", {}).items():
                    p["_dist_m"] = geo_dist.get(pid)
                    p["_source"] = "geosearch"
                    pages_by_id[pid] = p
                time.sleep(0.1)
    except Exception as e:
        print(f"  Geosearch error: {e}", flush=True)

    for q in cfg["queries"]:
        try:
            res = api_get({
                "action": "query", "format": "json", "generator": "search",
                "gsrsearch": q + " filetype:bitmap", "gsrnamespace": 6, "gsrlimit": 12,
                "prop": "imageinfo", "iiprop": "url|extmetadata|size|mime", "iiurlwidth": 960,
            })
            for pid, p in res.get("query", {}).get("pages", {}).items():
                if pid not in pages_by_id:
                    p["_dist_m"] = None
                    p["_source"] = f"search:{q}"
                    pages_by_id[pid] = p
            time.sleep(0.35)
        except Exception as e:
            print(f"  Search '{q}' error: {e}", flush=True)

    candidates = []
    for pid, p in pages_by_id.items():
        ii = (p.get("imageinfo") or [{}])[0]
        em = ii.get("extmetadata", {})
        lic = clean_html(em.get("LicenseShortName", {}).get("value", ""))
        if not OK_LIC.match(lic):
            continue
        candidates.append({
            "pageid": pid,
            "title": p.get("title", ""),
            "dist_m": p.get("_dist_m"),
            "source": p.get("_source"),
            "license": lic,
            "license_url": clean_html(em.get("LicenseUrl", {}).get("value", "")),
            "author": clean_html(em.get("Artist", {}).get("value", ""))[:120],
            "date": clean_html(em.get("DateTimeOriginal", {}).get("value", ""))[:40],
            "desc": clean_html(em.get("ImageDescription", {}).get("value", ""))[:180],
            "width": ii.get("width"),
            "height": ii.get("height"),
            "thumburl": ii.get("thumburl"),
            "thumbwidth": ii.get("thumbwidth"),
            "thumbheight": ii.get("thumbheight"),
            "page_url": ii.get("descriptionurl", ""),
        })
    candidates.sort(key=lambda c: (c["dist_m"] if c["dist_m"] is not None else 99999, c["title"]))
    results[site] = candidates
    print(f"  Valid licensed candidates: {len(candidates)}", flush=True)
    for c in candidates[:15]:
        print(f"    [{c['pageid']}] d={c['dist_m']}m | {c['license']} | {c['title']} | {c['author'][:30]}", flush=True)

cand_path.write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
