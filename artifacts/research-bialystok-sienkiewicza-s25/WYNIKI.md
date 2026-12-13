# Wyniki · research-bialystok-sienkiewicza-s25

Pakiet [README](../../research/refs-bialystok-sienkiewicza/README.md) i [manifest](../../research/refs-bialystok-sienkiewicza/manifest.csv). Stan początkowy bez pakietu. Po badaniu 38 zdjęć CC0 z opisem i sprawdzonym SHA-256, 4 plansze, 9 par O/G, 8 osi, 222 waye, 380 punktów, 50 relacji, 3 place, 9 kamer. Pliki osie, punkty, uzupelnienia, relacje, przejazd, miasto i ortho w CSV w pakiecie. Postęp w STATUS.md.

SOURCED [przejazd.csv] 32 połączone waye od C przez Tysiąclecia PP i Jurowiecką do Piłsudskiego, 1857,75 m w polu. Odrzucić szew Bitwy dla HGV (178208423). Brak potwierdzonego wjazdu na place. ESTIMATED promienie krawężników O7 około 8–11 m. UNVERIFIED przejazd zestawu, skrajnia, pionowe ograniczenia i aktualność oznakowania. Kadry i ortofoto obejrzane, bez odtwarzania marek.

[Testy](testy.txt) — wgpy.cmd -m pytest -p no:cacheprovider --basetemp=artifacts/research-bialystok-sienkiewicza-s25/pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py. 77 zaliczonych w 85,06 s. Brak pomiaru bazowego. Sprawdzono SHA zdjęć, ciągłość node i role relacji. Dane regionu i generatory bez zmian.

Zakres wyłącznie badawczy. Bez ingestu regionu, buildu, Unity, VQA i zapisu poza worktree. Brak osobnego ADR 0364. Lider powinien sprawdzić trasę w grafie ciężarówki z eksportem ograniczeń, szczególnie przejazd pod koleją i zmianę pasów na Sienkiewicza. Następnie wykonać kontrolę szwu i VQA High clear/overcast po imporcie. Nie aktywować zleceń bez potwierdzenia dostępu.
