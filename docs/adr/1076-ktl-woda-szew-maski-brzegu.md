# ADR 1076 — Ciągła maska brzegu wody KTL na szwie kafli

**Status:** Proposed (agent `grok-woda-szew-s25`, 2026-12-22). Odbiór playera i PNG High: `UNVERIFIED` (karta bez Unity).
**Data:** 2026-12-22

## Kontekst

Q10-05 koduje `COLOR_0.r = shore / 8 m`. `Q10Water.ShoreIndex` liczył brzeg wyłącznie z bieżącego kafla i pomijał cięcia na granicy. Na wspólnej krawędzi `podlaskie-092-090` / `092-091` niezależny przegląd zmierzył max |Δ| = 2,160 m (12/13 mokrych próbek > 0,25 m). Uznanie granicy kafla za ląd zrównałoby maskę, ale namalowałoby fałszywy brzeg w poprzek ciągłej wody.

## Decyzja

1. Przy publikacji wody kafel dokłada prawdziwe odcinki brzegu z ośmiu sąsiadów (N/S/E/W i narożniki), przesunięte o ±2048 m do lokalnego układu tego kafla. Halo sąsiada = `ShoreRangeM` (8 m).
2. Odczyty `.ktl` sąsiadów wykonuje `Prepare` (`Task.Run` przy streamingu). Brak nowego odczytu na głównym wątku publikacji.
3. Brak lub uszkodzony sąsiad zostawia lokalny indeks tego kafla; nie przerywa publikacji.
4. Test odbioru: na szwie `092-090`/`092-091` oraz na stykach jeziora `121-090` różnica `ShoreDistanceM` ≤ 0,05 m.

## Konsekwencje

Worker publikacji czyta do ośmiu dodatkowych kafli KTL. Czas `Prepare` rośnie; pomiar playera `Publication.Ms` zostaje `UNVERIFIED` do Q10-odbior. Geometria wody i kolizja bez zmian.
