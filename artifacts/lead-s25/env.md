## ŚRODOWISKO (ważne)
Smart App Control blokuje Pythona w nowych venv i `.venv\Scripts\python.exe` w starych worktree. Python generatora i pytest WYŁĄCZNIE przez `C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd` (cwd = ten worktree), np. `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py`. Prosty Python: `uv run --no-project python`. Nie twórz venv. Worktree `regen-wave-18-s25` to projekt buildu #11 — nie dotykaj go (chyba że zadanie mówi inaczej); nie pisz do `Data/raw/derived` ani `Data/Regions/*/generated`. Nie zmieniaj ProjectSettings. Nie usuwaj worktree agent-a492e5af856a32ed3, agent-a1e9a7a0a869fb425, win-build, regen-wave-16-s25. Bez Google Maps/Street View/Earth. Klucze/hasła/tokeny — nigdy. Commit po każdym kroku + STATUS.md. Po polsku. Raport → `artifacts/<nazwa zadania>/WYNIKI.md`.


## Kafle Podlasia: zwolnij dysk sam (właściciel 17.12)
Jeśli to zlecenie kafla `tile-podlaskie-*`, NA KOŃCU, po commicie i WYNIKI.md:
1. skopiuj prywatne produkty kafla (stage, Data/raw/derived/<kafel>, generated poza Git, KRTG) do `F:\kamion-archiwum\produkty-podlasie\<kafel>\` z manifestem SHA-256 (wzór: docs/produkty-podlasie-s25.md) i zweryfikuj kopię;
2. utwórz junction `C:\Users\matma\Documents\Claude\kamion\artifacts\produkty-podlasie\<kafel>` → ta kopia;
3. usuń z worktree ciężkie, nieśledzone katalogi (stage, Data/raw/derived, game/Library, Temp), zostawiając gałąź i commity. Worktree usunie lider po scaleniu.
