"""Buduje przyczyny-luki-ktl.csv (pogrupowany) + luki-do-eksportu.txt z zebranych dowodow."""
import csv
import json
import re
from pathlib import Path

OUT = Path("artifacts/mistral-ktl-luki-s25")
rows = {r["tile"]: r for r in json.loads((OUT / "analysis.json").read_text(encoding="utf-8"))}
hits = json.loads((OUT / "log_hits.json").read_text(encoding="utf-8"))
ver = json.loads((OUT / "verify_all.json").read_text(encoding="utf-8"))

WG = "cmd //c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd"
OUT_F = "F:/kamion-archiwum/ktl-podlasie"
RETRY = "C:/Users/matma/Documents/Claude/kamion/artifacts/codex-etap3-dane-s25/retry.py"

def ve_guid(tile):
    gs = []
    for h in hits.get(tile, []):
        m = re.search(r"invalid quantized footprint \('([0-9A-Fa-f-]+)'", h[3])
        if m:
            gs.append(m.group(1))
    return ";".join(sorted(set(gs)))

def log_summary(tile):
    parts = []
    for h in hits.get(tile, []):
        parts.append(f"{h[0]}@{h[1]}/{h[2]}: {h[3][:80]}")
    return " || ".join(parts)

def classify(r):
    t = r["tile"]
    if r["kind"] == "on_disk_not_in_manifest":
        return ("BRAK_MANIFESTU",
                "plik .ktl jest na F: i bitowo OK (audyt: decode OK), ale brak wpisu w manifest.json — "
                "karta codex-ktl-eksport2-038-s25 zapisala pliki 115-072/073, po czym padla na ValueError "
                "(kafel 115-074) przed publish() manifestu",
                f"ponowic eksport (idempotentny zapis + publish manifestu): {WG} tools/worldgen/ktl/export_batch.py "
                f"--tiles {t} --out {OUT_F} ; potem walidacja: {WG} tools/worldgen/ktl/export_batch.py --validate "
                f"--out {OUT_F} --tiles {t}")
    if r["kind"] == "extra_region":
        if r["missing_nmt_now"]:
            return ("BRAK_DANYCH",
                    f"kafel poza planem etapu 3 (katalog Data/Regions/{t} = region etapu 1/2, wykluczony z "
                    f"grid.etap3_ids(); nigdy nie zlecony do eksportu KTL, cards=0) ORAZ brak arkusza NMT "
                    f"{r['missing_nmt_now']} (dostepny w skorowidzu WFS GUGiK 2018-2025, najnowszy 2025-04-26, "
                    "ale nie pobrany)",
                    f"pobrac arkusz 1 m: https://opendata.geoportal.gov.pl/NumDaneWys/NMT/82040/82040_1690933_"
                    f"{r['missing_nmt_now']}.asc -> Data/raw/gugik/ktl-s25/ + wpis w Data/SourceManifests/"
                    f"gugik-nmt-ktl-s25.json (jak fetch_s25.save); potem: {WG} tools/worldgen/ktl/export_batch.py "
                    f"--tiles {t} --out {OUT_F}")
        return ("BRAK_MANIFESTU_PLANU",
                f"kafel poza planem etapu 3 (katalog Data/Regions/{t} = region etapu 1/2, wykluczony z "
                f"grid.etap3_ids(); nigdy nie zlecony do eksportu KTL, cards=0); dane TERAZ kompletne "
                f"(avail READY, nodata 0, footprints {ver.get(t, {}).get('footprints')})",
                f"decyzja lidera czy eksportowac osobno; komenda: {WG} tools/worldgen/ktl/export_batch.py "
                f"--tiles {t} --out {OUT_F} ; walidacja: {WG} tools/worldgen/ktl/export_batch.py --validate "
                f"--out {OUT_F} --tiles {t}")
    # gap
    ve = ve_guid(t)
    fp = ver.get(t, {}).get("footprints", "UNVERIFIED")
    hist = log_summary(t)
    if ve or fp == "RAISE":
        return ("BLAD_EKSPORTU",
                f"wave-1 BLOCKED z powodu brakujacych danych ({hist[:200]}); wave-2 (eksport2) padlo "
                f"wyjatkiem ValueError w tools/worldgen/ktl/footprints.py (zdegenerowany obrys budynku BDOT "
                f"powiatu 2005 po kwantyzacji 4 cm): guid={ve or '-'}; footprints.export teraz: {fp}"
                + (f" ({ver[t]['error']})" if fp == "RAISE" else " (teraz przechodzi)"),
                "najpierw naprawic footprints.py (obsługa zdegenerowanych pierscieni: make_valid/skip zamiast "
                "raise — decyzja lidera, patrz WYNIKI karty codex-ktl-eksport2-038-s25); potem: "
                f"{WG} tools/worldgen/ktl/export_batch.py --tiles {t} --out {OUT_F}")
    return ("BLAD_EKSPORTU_PARTII",
            f"dane teraz kompletne (avail READY, nodata={r['ext_nodata_nodes']}, footprints {fp}); wave-1 BLOCKED "
            f"brak danych: {hist[:160]}; w wave-2 kafel byl w liscie karty codex-ktl-eksport2-038-s25, ktora padla "
            f"na ValueError na kaflu podlaskie-115-074 PRZED dotarciem do tego kafla (brak linii OK/BLOCKED w logu "
            f"partii) — plik nigdy nie powstal",
            f"ponowic eksport listy (bez kafli z BLAD_EKSPORTU): {WG} tools/worldgen/ktl/export_batch.py "
            f"--list-file artifacts/mistral-ktl-luki-s25/luki-do-eksportu.txt --out {OUT_F} ; alternatywnie przez "
            f"retry.py (blokuje nodata): {WG} {RETRY} --list-file artifacts/mistral-ktl-luki-s25/luki-do-eksportu.txt "
            f"--out {OUT_F}")

order = {"BLAD_EKSPORTU": 1, "BLAD_EKSPORTU_PARTII": 2, "BRAK_DANYCH": 3, "BRAK_MANIFESTU_PLANU": 4,
         "BRAK_MANIFESTU": 5}
recs = []
for t, r in rows.items():
    grupa, przyczyna, komenda = classify(r)
    recs.append({
        "grupa": grupa,
        "kafel": t,
        "rodzaj": r["kind"],
        "w_planie_etap3": r["in_plan_etap3"],
        "katalog_region_etap12": r["in_regions_dir"],
        "plik_na_F": r["on_disk_F"],
        "wpis_w_manifest_F": r["in_manifest_F"],
        "dostępnosc_teraz": r["avail_reasons"] or "READY",
        "powiaty": r["powiaty_now"],
        "nodata_nodes_extended": r["ext_nodata_nodes"],
        "brakujace_arkusze_teraz": r["missing_nmt_now"],
        "udzial_wojewodztwa": r["woj_share"],
        "footprints_export_teraz": ver.get(t, {}).get("footprints", "UNVERIFIED"),
        "karty_z_luke": r["dispatched_cards"],
        "logi_wave1_wave2": log_summary(t)[:400],
        "przyczyna": przyczyna,
        "komenda_naprawy": komenda,
    })
recs.sort(key=lambda x: (order.get(x["grupa"], 99), x["kafel"]))

cols = list(recs[0].keys())
with (OUT / "przyczyny-luki-ktl.csv").open("w", newline="", encoding="utf-8-sig") as f:
    w = csv.DictWriter(f, fieldnames=cols)
    w.writeheader()
    w.writerows(recs)

# lista do eksportu: wszystkie luki planu oprócz tych, ktore TERAZ padaja w footprints (BLAD_EKSPORTU z RAISE)
raise_now = {t for t, v in ver.items() if v.get("footprints") == "RAISE"}
gaps = [r["tile"] for r in rows.values() if r["kind"] == "gap"]
do_eksportu = [t for t in gaps if t not in raise_now]
(OUT / "luki-do-eksportu.txt").write_text("\n".join(do_eksportu) + "\n", encoding="utf-8")
(OUT / "luki-blad-footprints.txt").write_text("\n".join(sorted(raise_now)) + "\n", encoding="utf-8")

from collections import Counter
print(Counter(r["grupa"] for r in recs))
print("do eksportu:", len(do_eksportu), "| nadal RAISE:", sorted(raise_now))
