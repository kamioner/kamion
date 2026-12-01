"""Curate final <= 960 px Wikimedia Commons reference thumbnails into ref/, verify metadata, write manifest.jsonl & REFERENCJE.md."""
import hashlib
import json
import re
import urllib.parse
import urllib.request
from pathlib import Path
from PIL import Image

OUT = Path(__file__).resolve().parent
POOL = OUT / "pool"
REF = OUT / "ref"
REF.mkdir(parents=True, exist_ok=True)
API = "https://commons.wikimedia.org/w/api.php"
UA = "kamion-landmarks-research/1.0 (https://commons.wikimedia.org; educational-gis-research) python-urllib/3"


def clean_html(s):
    return re.sub(r"<[^>]+>", "", s or "").strip()


# Load all metadata dicts
meta_by_title = {}
for fname in (
    "commons_candidates.json", "commons_extra.json", "commons_suprasl_extra.json",
    "commons_cat_files.json", "commons_staniec.json", "commons_extra2.json",
):
    p = OUT / fname
    if not p.exists():
        continue
    data = json.loads(p.read_text("utf-8"))
    items = data if isinstance(data, list) else [x for v in data.values() for x in v]
    for it in items:
        meta_by_title[it["title"]] = it
        meta_by_title[it["title"].replace(" ", "_")] = it

CURATED = [
    # 1. Etap 4: Monaster w Supraslu (5)
    ("Monaster Zwiastowania NMP w Supraślu (DW676)", "monaster_01_widok_dw676_rondo.jpg", "mon03_brama_sw.jpg", "File:Polska, Supraśl, ul. Klasztorna 1; Monastyr, brama - dzwonnica, widok z SW.jpg"),
    ("Monaster Zwiastowania NMP w Supraślu (DW676)", "monaster_02_lot_cala_lawra.jpg", "staniec_04.jpg", "File:Monaster w Supraślu 2026.jpg"),
    ("Monaster Zwiastowania NMP w Supraślu (DW676)", "monaster_03_brama_dzwonnica.jpg", "staniec_01.jpg", "File:Brama - dzwonnica monasteru.jpg"),
    ("Monaster Zwiastowania NMP w Supraślu (DW676)", "monaster_04_cerkiew_zwiastowania.jpg", "staniec_02.jpg", "File:Cerkiew Zwiastowania w Supraślu.jpg"),
    ("Monaster Zwiastowania NMP w Supraślu (DW676)", "monaster_05_palac_opatow_rzeka.jpg", "staniec_07.jpg", "File:Rzeka Supraśl, Pałac Opatów.jpg"),

    # 2. Etap 4: Most lukowy DW676 na rzece Suprasl (3 - z wyraźnym zastrzeżeniem kontekstu)
    ("Most łukowy DW676 na Supraśli", "suprasl_most_01_dolina_most_w_tle.jpg", "br09_plaza_monaster.jpg", "File:Rzeka Supraśl, plaża, monaster.jpg"),
    ("Most łukowy DW676 na Supraśli", "suprasl_most_02_dolina_rzeki_kontekst.jpg", "br05_plaza_04.jpg", "File:Rzeka Supraśl i Plaża Miejska 04.jpg"),
    ("Most łukowy DW676 na Supraśli", "suprasl_most_03_dw676_za_supraslem.jpg", "br12_podsuprasl_dw676.jpg", "File:Podlaskie - Supraśl - DW676 - Podsupraśl;Podsokołda.JPG"),

    # 3. Etap 4: Koscioly i Palac Buchholtza w Supraslu (4)
    ("Kościoły i Pałac Buchholtza w Supraślu", "suprasl_miasto_01_panorama_koscioly.jpg", "staniec_08.jpg", "File:Supraskie kościoły, monaster.jpg"),
    ("Kościoły i Pałac Buchholtza w Supraślu", "suprasl_miasto_02_widok_ogolny.jpg", "staniec_09.jpg", "File:Supraśl - widok ogólny.jpg"),
    ("Kościoły i Pałac Buchholtza w Supraślu", "suprasl_miasto_03_kosciol_trojcy.jpg", "sup02_trojcy5.jpg", "File:Supraśl Kościół Św. Trójcy 5.JPG"),
    ("Kościoły i Pałac Buchholtza w Supraślu", "suprasl_miasto_04_palac_buchholtza.jpg", "staniec_05.jpg", "File:Pałac Buchholtzów - Supraśl.jpg"),

    # 4. Etap 5: Kosciol i dzwonnica w Korycinie (5)
    ("Kościół Znalezienia i Podwyższenia Krzyża Świętego w Korycinie (DK8)", "korycin_kosciol_01_sylwetka_dk8_noc.jpg", "korc_ex1.jpg", "File:Korycin Kościół Znalezienia i Podwyższenia Krzyża Świętego DSC0- 9137.jpg"),
    ("Kościół Znalezienia i Podwyższenia Krzyża Świętego w Korycinie (DK8)", "korycin_kosciol_02_bok_s_shiftn.jpg", "korc02_facade_shiftn.jpg", "File:Korycin Kościół Znalezienia i Podwyższenia Krzyża Świętego DSC 9100 ShiftN.jpg"),
    ("Kościół Znalezienia i Podwyższenia Krzyża Świętego w Korycinie (DK8)", "korycin_kosciol_03_fasada_dzien.jpg", "korc_ex4.jpg", "File:Podlaskie - Korycin - Korycin - Białostocka - Kościół ZiPKŚ - Front;wejście - v-ENE.jpg"),
    ("Kościół Znalezienia i Podwyższenia Krzyża Świętego w Korycinie (DK8)", "korycin_kosciol_04_bok_n_wieze.jpg", "korc04_bok_n_wieze.jpg", "File:Podlaskie - Korycin - Korycin - Białostocka - Kościół ZiPKŚ - Bok N - Wieże - v-SE.jpg"),
    ("Kościół Znalezienia i Podwyższenia Krzyża Świętego w Korycinie (DK8)", "korycin_kosciol_05_dzwonnica.jpg", "korc03_dzwonnica.jpg", "File:Podlaskie - Korycin - Korycin - Białostocka - Kościół ZiPKŚ - Dzwonnica - Front - v-W.jpg"),

    # 5. Etap 5: Rynek w Korycinie (4)
    ("Rynek w Korycinie (DK8)", "korycin_rynek_01_pano.jpg", "korr01_rynek_pano.jpg", "File:Podlaskie - Korycin - Korycin - Rynek - Pano - v-E.jpg"),
    ("Rynek w Korycinie (DK8)", "korycin_rynek_02_obelisk_plac.jpg", "korr03_pomnik_zala01.jpg", "File:Korycin pomnik 01.jpg"),
    ("Rynek w Korycinie (DK8)", "korycin_rynek_03_urzad_gminy.jpg", "korr05_urzad_gminy.jpg", "File:Podlaskie - Korycin - Korycin - Knyszyńska - Urząd gminy - bok E;S - v-W.jpg"),
    ("Rynek w Korycinie (DK8)", "korycin_rynek_04_zielen_plac.jpg", "korr02_rynek_przykuta.jpg", "File:Korycin rynek 16.07.2009 p.jpg"),

    # 6. Etap 6: Kosciol sw. Agnieszki w Goniadzu (4)
    ("Kościół św. Agnieszki w Goniądzu (DW670)", "goniadz_01_panorama_skarpa.jpg", "gon_001xx.jpg", "File:Goniądz001xx.jpg"),
    ("Kościół św. Agnieszki w Goniądzu (DW670)", "goniadz_02_bok_wieze_mur.jpg", "gon01_kosciol_panoramio.jpg", "File:Kościół w Goniądzu - panoramio.jpg"),
    ("Kościół św. Agnieszki w Goniądzu (DW670)", "goniadz_03_fasada_zachod.jpg", "gon04_przed_kosciolem.jpg", "File:Przed kościołem Św. Agnieszki - panoramio.jpg"),
    ("Kościół św. Agnieszki w Goniądzu (DW670)", "goniadz_04_prezbiterium_kaplica.jpg", "gon05_ruminowicz1.jpg", "File:Goniądz kościół 1.JPG"),

    # 7. Etap 6: Suchowola - Srodek Europy i Luk Papieski (4)
    ("Suchowola — Środek Europy i Łuk Papieski (DW670/DK8)", "suchowola_centrum_01_luk_papieski.jpg", "suc08_kosciol_suchowola.jpg", "File:2016-08-27-172339 E-CenterPL.jpg"),
    ("Suchowola — Środek Europy i Łuk Papieski (DW670/DK8)", "suchowola_centrum_02_kamien_europy.jpg", "suc03_kamien_europy.jpg", "File:Podlaskie - Suchowola - Suchowola - Kościuszki - Park - Kamień centrum Europy 20110925 01.JPG"),
    ("Suchowola — Środek Europy i Łuk Papieski (DW670/DK8)", "suchowola_centrum_03_luk_krata.jpg", "suc02_luk_kundzicz.jpg", "File:Podlaskie - Suchowola - Suchowola - Kościuszki - Park - Łuk papieski 20110925 02.JPG"),
    ("Suchowola — Środek Europy i Łuk Papieski (DW670/DK8)", "suchowola_centrum_04_plac_kosciuszki.jpg", "suc_2020_a.jpg", "File:20200731 104246 Województwo podlaskie.jpg"),

    # 8. Etap 6: Kosciol sw. Piotra i Pawla w Suchowoli (3)
    ("Kościół św. Piotra i Pawła w Suchowoli (DW670/DK8)", "suchowola_kosciol_01_fasada.jpg", "suc_facade01.jpg", "File:Suchowola - Church of Peter and Paul 02.jpg"),
    ("Kościół św. Piotra i Pawła w Suchowoli (DW670/DK8)", "suchowola_kosciol_02_ukos_mur.jpg", "suc_pip01.jpg", "File:Podlaskie - Suchowola - Suchowola - Kościuszki 3 - Kościół PiP 20110925 01.JPG"),
    ("Kościół św. Piotra i Pawła w Suchowoli (DW670/DK8)", "suchowola_kosciol_03_bok_park.jpg", "suc05_kosciol_pip04.jpg", "File:Podlaskie - Suchowola - Suchowola - Kościuszki 3 - Kościół PiP 20110925 04.JPG"),
]

# Query any missing titles once
missing_titles = [t for _, _, _, t in CURATED if t not in meta_by_title]
if missing_titles:
    url = API + "?" + urllib.parse.urlencode({
        "action": "query", "format": "json", "titles": "|".join(missing_titles),
        "prop": "imageinfo", "iiprop": "url|extmetadata|size", "iiurlwidth": 960, "iiurlheight": 960,
    })
    res = json.loads(urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": UA}), timeout=15).read().decode("utf-8"))
    for pid, p in res.get("query", {}).get("pages", {}).items():
        ii = (p.get("imageinfo") or [{}])[0]
        em = ii.get("extmetadata", {})
        rec = {
            "pageid": pid, "title": p.get("title", ""),
            "license": clean_html(em.get("LicenseShortName", {}).get("value", "")),
            "license_url": clean_html(em.get("LicenseUrl", {}).get("value", "")),
            "author": clean_html(em.get("Artist", {}).get("value", ""))[:120],
            "date": clean_html(em.get("DateTimeOriginal", {}).get("value", ""))[:40],
            "desc": clean_html(em.get("ImageDescription", {}).get("value", ""))[:180],
            "page_url": ii.get("descriptionurl", ""),
        }
        meta_by_title[rec["title"]] = rec
        meta_by_title[rec["title"].replace(" ", "_")] = rec

manifest_rows = []
md_rows = []
for obj_label, dst_name, src_name, title in CURATED:
    src = POOL / src_name
    dst = REF / dst_name
    im = Image.open(src)
    w, h = im.size
    if max(w, h) > 960:
        im.thumbnail((960, 960), Image.Resampling.LANCZOS)
        im.save(dst, quality=92)
        w, h = im.size
    else:
        dst.write_bytes(src.read_bytes())
    sha = hashlib.sha256(dst.read_bytes()).hexdigest()
    rec = meta_by_title[title]
    author = rec.get("author", "").replace("|", "/").strip() or "Nieznany"
    lic = rec.get("license", "").strip()
    lic_url = rec.get("license_url", "").strip()
    page_url = rec.get("page_url", "").strip()
    manifest_rows.append({
        "file": dst_name,
        "object": obj_label,
        "commons_title": rec["title"],
        "page_url": page_url,
        "author": author,
        "license": lic,
        "license_url": lic_url,
        "width_px": w,
        "height_px": h,
        "sha256": sha,
    })
    lic_link = f"[{lic}]({lic_url})" if lic_url else lic
    short_title = rec["title"].replace("File:", "")
    md_rows.append(f"| `{dst_name}` | {obj_label} | [{short_title}]({page_url}) | {author} | {lic_link} | {w}×{h} | `{sha[:12]}` |")
    print(f"CURATED {dst_name}: {w}x{h} | {lic} | {author[:30]} | {sha[:12]}")

(REF / "manifest.jsonl").write_text("\n".join(json.dumps(r, ensure_ascii=False) for r in manifest_rows) + "\n", encoding="utf-8")

header = """# Rejestr referencji — obiekty charakterystyczne etapów 4–6 (`agy-landmarks-etap456-s25`)

Wszystkie zdjęcia poniżej pochodzą z Wikimedia Commons (wolne licencje: CC0 / CC BY / CC BY-SA) albo z otwartych zasobów GUGiK (ortofotomapa 0,25 m, NMT/NMPT 1 m, BDOT10k, LoD1/LoD2). Żaden piksel zdjęć nie trafia do tekstur ani buildu gry; służą wyłącznie jako referencja proporcji, konstrukcji i kolorystyki (D43, `docs/LICENSES.md`).

| Plik lokalny | Obiekt | Źródło (Wikimedia Commons) | Autor | Licencja | Wymiary (px) | SHA-256 (skrót) |
|---|---|---|---|---|---|---|
"""
footer = """
### Lokalne wycinki GUGiK (w `ref/`)
- `ortho_suprasl_monaster.jpg`, `ortho_suprasl_monaster_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024, arkusz `N-34-107-B-c-2-3`).
- `ortho_suprasl_most.jpg`, `ortho_suprasl_most_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024, arkusz `N-34-107-B-c-2-3`).
- `ortho_suprasl_wiadukt.jpg`, `ortho_suprasl_wiadukt_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024, arkusz `N-34-107-B-c-3-2`).
- `ortho_korycin_kosciol.jpg`, `ortho_korycin_kosciol_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024/2025, arkusz `N-34-95-C-a-4-2`).
- `ortho_korycin_rynek.jpg`, `ortho_korycin_rynek_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024/2025, arkusze `N-34-95-C-a-4-1`, `N-34-95-C-a-4-2`).
- `ortho_goniadz_kosciol.jpg`, `ortho_goniadz_kosciol_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024/2025, arkusz `N-34-94-C-b-2-2`).
- `ortho_suchowola_centrum.jpg`, `ortho_suchowola_centrum_zoom.jpg` — GUGiK Ortofotomapa RGB 0,25 m (2024/2025, arkusz `N-34-95-A-c-2-2`).

Źródło danych GUGiK: Główny Urząd Geodezji i Kartografii (`geoportal.gov.pl`); dane LoD1/LoD2: CC BY 4.0; dane OSM: © OpenStreetMap contributors (ODbL 1.0).
"""
(REF / "REFERENCJE.md").write_text(header + "\n".join(md_rows) + "\n" + footer, encoding="utf-8")
print(f"Wrote {len(manifest_rows)} curated refs to {REF}")
