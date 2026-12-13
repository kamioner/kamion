# B-066 · Ślady dłoni na kierownicy w widoku kierowcy

chwyt-kierownicy · M (WORKING_VALUE) · Kabina · priorytet 2/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-066. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

ADR 0083 i materiały leather_wheel oraz leather_wheel_perf. Sprawdź eksport maski i odczyt roughness. W generatorze ogranicz wytarcie do stref chwytu według dostępnej referencji. Zachowaj perforację i matowy środek. Nie zmieniaj dachu, fotela ani kotwic.

## Pliki do edycji

- `tools/blender/truck/interior/build_interior.py`
- `tools/blender/truck/interior/materials.py`
- `tools/blender/truck/interior/make_textures.py`

## Odbiór

Porównaj kadr zza kierownicy i zbliżenie przy niskim słońcu oraz w chmurach. Pokaż próbki szorstkości chwytu i poza nim przed oraz po eksporcie. Brak jasnego pierścienia i szwu przy obrocie. Sprawdź check_export.py, Low i High bez zwiększenia liczby materiałów.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
