"""Read GUGiK sheet indexes and WMS package metadata. No asset downloads."""
from concurrent.futures import ThreadPoolExecutor
import csv
import json
import re
import time
import xml.etree.ElementTree as ET

import requests
from shapely.geometry import Polygon, box
from shapely.ops import unary_union

from pomiar import FWD, OUT, bounds
from gugik_index import INDEX_SERVICES, WSS, parse_features

PACKAGES = {
    "BDOT10k": ("BDOT/WMS/PobieranieBDOT10k", "Powiaty", "/{teryt}_GPKG.zip"),
    "LoD1": ("FOTO/WMS/ModeleBudynkow3D", "Modele_3D_budynkow_LoD1_2024", "/{teryt}.zip"),
    "LoD2": ("FOTO/WMS/ModeleBudynkow3D", "Modele_3D_budynkow_LoD2_2017", "/{teryt}_gml.zip"),
}
COUNTIES = {
    "2002": (23.00, 53.21),     # białostocki
    "2003": (23.27, 52.86),     # bielski
    "2007": (22.36, 53.15),     # łomżyński
    "2011": (23.50, 53.40),     # sokólski
    "2013": (22.58, 53.09),     # wysokomazowiecki
    "2014": (22.29, 53.02),     # zambrowski
    "2061": (23.17, 53.12),     # Białystok
}
YEARS = (2026, 2025, 2024, 2023, 2022, 2021, 2020, 2019, 2018)


def session():
    s = requests.Session()
    s.headers["User-Agent"] = "road-plan-metadata/1.0"
    return s


def get(s, url, params):
    for attempt in range(2):
        try:
            r = s.get(url, params=params, timeout=(8, 24))
            r.raise_for_status()
            return r
        except requests.RequestException:
            if attempt == 1:
                raise
            time.sleep(2)
        finally:
            time.sleep(0.5)


def sheets_for_product(product, routes):
    s = session()
    endpoint, template, _ = INDEX_SERVICES[product]
    cap = get(s, endpoint, {"SERVICE": "WFS", "VERSION": "1.0.0", "REQUEST": "GetCapabilities"})
    names = {node.text.split(":")[-1] for node in ET.fromstring(cap.content).iter()
             if node.tag.rsplit("}", 1)[-1] == "Name" and node.text}
    rows, requests_log = [], []
    for code, result in routes.items():
        cells = {tuple(v["ij"]) for v in result["visits"] + result["back_visits"]}
        remains = {ij: box(*bounds(*ij)) for ij in cells}
        for year in YEARS:
            layer = template.format(year=year)
            if layer.split(":")[-1] not in names:
                requests_log.append((product, code, year, "warstwa nieobecna w GetCapabilities"))
                continue
            if not any(poly.area > 1 for poly in remains.values()):
                break
            extent = unary_union([poly for poly in remains.values() if poly.area > 1]).bounds
            params = {"SERVICE": "WFS", "VERSION": "1.0.0", "REQUEST": "GetFeature",
                      "TYPENAME": layer, "SRSNAME": "EPSG:2180",
                      "BBOX": ",".join(str(round(x, 2)) for x in extent)}
            try:
                response = get(s, endpoint, params)
                root = ET.fromstring(response.content)
                if root.tag.rsplit("}", 1)[-1] != "FeatureCollection":
                    raise ValueError(root.tag)
                sheets = parse_features(product, layer, response.content)
            except (requests.RequestException, ValueError, ET.ParseError) as error:
                requests_log.append((product, code, year, f"UNVERIFIED {type(error).__name__}"))
                continue
            requests_log.append((product, code, year, f"{len(sheets)} rekordów"))
            sheets.sort(key=lambda hit: hit.date or "", reverse=True)
            for hit in sheets:
                if not hit.ring or not hit.url:
                    continue
                geom = Polygon(hit.ring)
                if not geom.is_valid:
                    geom = geom.buffer(0)
                for ij, remaining in remains.items():
                    if remaining.area <= 1 or not remaining.intersects(geom):
                        continue
                    overlap = remaining.intersection(geom).area
                    if overlap <= 1:
                        continue
                    rows.append((code, product, *ij, hit.attrs.get("godlo"), year,
                                 hit.date, round(overlap), "arkusz"))
                    remains[ij] = remaining.difference(geom)
        for ij, poly in remains.items():
            if poly.area > 1:
                rows.append((code, product, *ij, "", "", "", round(poly.area), "UNVERIFIED"))
    return rows, requests_log


def packages():
    s = session()
    rows = []
    for teryt, ll in COUNTIES.items():
        x, y = FWD.transform(*ll)
        for product, (path, layer, suffix) in PACKAGES.items():
            params = {"SERVICE": "WMS", "VERSION": "1.3.0", "REQUEST": "GetFeatureInfo",
                      "LAYERS": layer, "QUERY_LAYERS": layer, "CRS": "EPSG:2180",
                      "BBOX": f"{y-100},{x-100},{y+100},{x+100}", "WIDTH": 101, "HEIGHT": 101,
                      "I": 50, "J": 50, "INFO_FORMAT": "text/html", "FORMAT": "image/png"}
            try:
                response = get(s, f"{WSS}/{path}", params)
                expected = suffix.format(teryt=teryt)
                links = re.findall(r'https://opendata\.geoportal\.gov\.pl/[^"<>\s]+\.zip', response.text)
                link = next((url for url in links if url.endswith(expected)), "")
                status = "metadane OK" if link else "UNVERIFIED"
            except requests.RequestException:
                status, link = "UNVERIFIED", ""
            rows.append((teryt, product, *ll, status, link))
    return rows


def write_csv(name, fields, rows):
    with (OUT / name).open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(fields)
        writer.writerows(rows)


def main():
    routes = json.loads((OUT / "osm-pomiar.json").read_text(encoding="utf-8"))["routes"]
    with ThreadPoolExecutor(max_workers=2) as pool:
        future_nmt = pool.submit(sheets_for_product, "NMT", routes)
        future_orto = pool.submit(sheets_for_product, "ORTO", routes)
        nmt, log_nmt = future_nmt.result()
        orto, log_orto = future_orto.result()
    write_csv("arkusze.csv", ("korytarz", "produkt", "i", "j", "godlo", "rok",
                              "akt_data", "powierzchnia_m2", "status"), nmt + orto)
    write_csv("zapytania-wfs.csv", ("produkt", "korytarz", "rok", "odpowiedz"), log_nmt + log_orto)
    write_csv("paczki-powiatowe.csv", ("teryt", "produkt", "lon", "lat", "status", "link_metadanych"),
              packages())


if __name__ == "__main__":
    main()
