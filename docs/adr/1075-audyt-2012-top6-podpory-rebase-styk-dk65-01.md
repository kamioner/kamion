# ADR 1075 — Audyt 20.12, TOP 6: podpory naczepy po rebase i styk dk65-01 z sąsiadami

**Status:** przyjęta (zmiana na gałęzi `codex-audyt-fix-dk65-s25`, 2026-12-20); dziura na szwie S dk65-01 otwarta jako karta `artifacts/codex-audyt-fix-dk65-s25/KARTA-dk65-01-seam-w310634008.md`
**Data:** 2026-12-20

## Decyzja

1. **Podpory po rebase (ustalenie 8 audytu codex-audyt-codex-s25):** aktywne kotwice przylgnięcia nóg
   (`TrailerModel.LegContact`, `_legAnchor`) są w układzie światowym i dostają ten sam offset co świat:
   nowa metoda `TrailerModel.OffsetWorldAnchors(Vec3)`, podpięta w `TrailerBody` pod
   `FloatingOrigin.Moved` — ten sam wzorzec co `CameraRig.OnOriginMoved` (ADR 0235). Bez tego cały offset
   rebase'u (kafle 2048 m) wchodził do sprężyny stycznej i wymuszał tarcie graniczne na podporach.
2. **Styk dk65-01 (ustalenie 9):** szwy przekrojowe kafla są czyste (0 FAIL), natomiast potwierdzono realną
   dziurę na południowym szwie z `dk8-s8-jeroniki`: way 310634008 (zjazd S8) biegnie wzdłuż szwu y = 595199,
   a jego środek opada do y = 595196,89 — czyli po stronie jeronik — więc dk65-01 dostaje tylko dwa pieńki
   przecinające szw i nie buduje paska asfaltu po swojej stronie (klin x ≈ 768830–768851, głębokość do
   połowy szerokości jezdni ~2,4 m). Naprawa wymaga zmiany w `roadgraph.py` + rebuild kafli — wydzielone jako
   karta `artifacts/codex-audyt-fix-dk65-s25/KARTA-dk65-01-seam-w310634008.md`; w tym zadaniu bez build_world.
3. **junction_checks dla dk65-01:** kafel nie miał `junction_checks.authored.json` (sąsiad
   bialystok-knyszynska ma w nim `j9_seam_w_dk65_01`). Plik wygenerowany (91 wpisów: 86 skrzyżowań
   degree ≥ 3 + 5 punktów szwów na 4 krawędziach, w tym feralny południowy).

## Ustalenia i dowody (audyt 20.12, gałąź codex-audyt-fix-dk65-s25, baza 51ba5dd64b)

Podpory po rebase:

| Pomiar | Wynik |
|---|---|
| `dotnet test tools/physics-runner/Tests` (offline, D107) | 457/457 PASS (przed: 450/450; +1 nowy `LegRebaseTests`) |
| Baza (naczepa na podporach, 25 s, `couple_uncouple@empty`) | F = 68 670,0 N, LandingGearLoad = 22 472,4 N |
| Rebase o (2048, 0, −2048) **z poprawką** (kotwice + ciało) | ΔF = 0,000007 N, ΔT = 0,000022 N·m (szum fp) |
| Rebase **bez poprawki** (stan przed audytem) | ΔF = 13 483,2 N — tarcie graniczne na podporach (cap = μ·Fn) |

Styk dk65-01 (wszystkie 4 szwy: E bialystok-knyszynska x=770827, N dk65-02 y=597247, W s8-01 x=768779,
S dk8-s8-jeroniki y=595199):

| Narzędzie | Wynik |
|---|---|
| `qa/seams.py` (przekroje, ADR 0224/0275) | 4 pary: 0 FAIL / 0 UWAGA / 16 PRZEJŚCIE (tapery ADR 0275) — `seams_dk65-01.md` |
| `qa/seam_z.py` (wysokość + kolizja na szwie) | 49 PASS / 3 UNVERIFIED — `seam_z_all.log` |
| UNVERIFIED na W (s8-01, way 183639794 / 305447699) | artefakt sondy wzdłuż stycznej: siatka 0,3–2 m przez szew daje asfalt po obu stronach, Δz ≤ 0,013 m — `probe_west_seam.py` |
| UNVERIFIED na S (way 310634008, 768854.5, 595199.0): None / 133.892 | **potwierdzona dziura**: siatka `probe_grid.py` — dk65-01 brak asfaltu na +0,3/+1/+2 m N dla x 768828–768848, jeroniki ma z = 133,33–133,85 na −0,3 m S |
| Graf | dk65-01 nie ma krawędzi `Bw310634008:...:0e–1s`; jest tylko w dk8-s8-jeroniki (`0s–0e`) — `probe_310634008.py`, `probe_shapely.py` |

## Zmiana

- `game/Assets/_Project/Vehicle/Physics/TrailerModel.cs` — `OffsetWorldAnchors(Vec3)` przesuwa aktywne
  (`_legStick`) kotwice o offset rebase'u.
- `game/Assets/_Project/Vehicle/Runtime/TrailerBody.cs` — `OnEnable/OnDisable` podpina
  `FloatingOrigin.Moved` → `Model.OffsetWorldAnchors(offset.ToCore())`.
- `tools/physics-runner/Tests/LegRebaseTests.cs` — regresja offline: dwa identyczne postoje na podporach,
  rebase z/bez przesunięcia kotwic (liczby w tabeli wyżej).
- `Data/Regions/dk65-01/junction_checks.authored.json` — 91 checks (generator:
  `artifacts/codex-audyt-fix-dk65-s25/gen_junction_checks_dk65_01.py`).

## Otwarte

- Dziura na szwie S dk65-01 (way 310634008): karta `KARTA-dk65-01-seam-w310634008.md` — zmiana
  `roadgraph.py` (odcinki w marginesie szwu do obu kafli; każdy obcina mesh do swojego bbox), rebuild
  dk65-01 + dk8-s8-jeroniki, `seam_z.py` zielony, `junction_topview.py` dla `seam_s_dk8s8jeroniki_w310634008`,
  visual-qa High clear/overcast. **Nie zrobione tutaj — wymaga build_world.**
- Hook Unity (`TrailerBody.OnOriginMoved`) UNVERIFIED (D107) — do zbiorczego EditMode lidera.
- `seam_z.py` na szwach W daje UNVERIFIED mimo ciągłości (sondy wzdłuż stycznej wychodzą poza asfalt
  przy większych odległościach) — opcjonalna poprawka narzędzia.
