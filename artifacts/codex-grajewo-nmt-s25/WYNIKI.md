# Grajewo — odbiór NMT etapu 3
Gałąź `codex-grajewo-nmt-s25`. Audyt etapu 3 przeszedł z 22/23 do 23/23 PASS. Grajewo-01 z marginesem 32 m miało 368 luk w 68 składowych (największa 9), po zmianie ma 0 luk i 0 składowych.
Przyczyną były wartości NoData na styku dwóch arkuszy z 2022 r. Oba godła były w planie i cache. W (750378, 623464) oba ASC miały −9999. Mozaika z 2025 r. daje 179,76 m.
Wśród brakujących węzłów 282 przypadały na N-34-94-D-a-3-3, a 86 na N-34-94-D-c-1-1. Wszystkie odzyskane wysokości zawiera `wezly.csv`.
Pobrano z oficjalnych adresów ze skorowidza NMT-2025 zadania codex-gugik-etap3-s25 dwa arkusze 1 m, PL-1992 / PL-EVRF2007-NH. Rozmiary sprawdzono względem HTTP HEAD.
- N-34-94-D-a-3-3 — 36 813 850 B, SHA-256 `0010848988d16cfc72131cc7034afb60a1375e9a1087337e146bb67ac35f2540`.
- N-34-94-D-c-1-1 — 36 802 586 B, SHA-256 `4f8f06c8be0eee201544984ee2cdd66657cd04caa7440357b8e4f140e54b011f`.

Zmieniono arkusze.csv, cache.csv, manifest gugik-nmt-2025-d67-etap3, indeksy dostępności i wave-offline-nmt kafli 01 i 02 (wspólne godło), STATUS.md i niniejszy raport.
Dowody: przed.csv, audit.csv, audit.log, wezly.csv, build.log, build_manifest.json i budzety.txt. W etapie 3 surowe pokrycie jest pełne na 22 kaflach; na kaflu 04 audyt akceptuje jedną naprawialną próbkę.
Prywatny build_region --offline-index z ortofotomapą zakończył się kodem 0: 78 węzłów, 75 krawędzi, 236 budynków. Wysokości 2049 × 2049, missing_samples = 0. Cztery wskazane zestawy testów: 63 PASS.
Unity i build_world pominięto zgodnie z ograniczeniem zadania; brak renderów High clear/overcast.
Lider po integracji gałęzi wykonuje z katalogu repozytorium polecenia:
```powershell
Copy-Item artifacts/codex-grajewo-nmt-s25/nmt-grajewo-2025 Data/raw/ -Recurse -Force
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/wave_inputs.py Data/Plans/d67-etap3
```
