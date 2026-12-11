# B-174 · Oświetlenie obu kafli na szwie

**EditMode PASS. Odbiór na zaimportowanym szwie UNVERIFIED.** Gałąź `codex-g-latarnie-na-szwie-s25`, kod `e2efe99e1`. Bazą był dostarczony `fc8c85a75`, którego kod gry jest identyczny z bazą triage’u `1fae0ade2`.

| Próba syntetyczna Win64 EditMode | Baza | Po zmianie |
|---|---:|---:|
| Głowice po publikacji A→B i B→A, po 2 na kafel | 2 | 4 |
| Przejście w obie strony i rebase, PC High, głowice / pule / włączone spoty | UNVERIFIED | 20 / 16 / 6 |
| PC Low, głowice / pule / włączone spoty | UNVERIFIED | 20 / 8 / 0 |
| Wyłączenie pierwszego, potem ostatniego źródła, PC High | UNVERIFIED | 10 / 10 / 6 → 0 / 0 / 0 |

- `WorldInstances.cs` publikuje oprawy aktywnego kafla w jego współrzędnych lokalnych i usuwa jego wpis przy wyłączeniu. `StreetLamps.cs` uwzględnia położenia wszystkich źródeł i ponownie wybiera światła po zmianie położenia korzenia. Używa tych samych limitów i parametrów optyki ADR 0191. Bufory rejestru są używane ponownie przy rebase. Alokacje w playerze pozostają UNVERIFIED.
- `StreetLampOpticsTests.cs` sprawdza cykl życia źródeł, obie kolejności publikacji, oba kierunki ruchu kamery, rebase, ponowną publikację, barwy, osie i limity. Baza 10 PASS i 2 FAIL. Po zmianie 13/13 PASS. [Baza](baseline.log) · [EditMode](editmode.log)
- Cztery bramki GIS. 77/77 PASS w przebiegu z czterema wskazanymi plikami, 141,86 s. [Log pytest](budgets.log)
- Pierwsze otwarcie Unity przerwał brak miejsca na D:. Powtórzenie użyło tymczasowego `game/Library` na C:. [Log diagnostyczny](editor-disk.log)
- Do odbioru z VQA i playera pozostają pomiary rzeczywistej pary sąsiadów, jazda w obie strony i obejrzenie PNG nocnych. Worktree nie ma zaimportowanych scen pary C ↔ Maczka. Punkt startowy próby lidera to szew DK8, EPSG:2180 E 776971,0 / N 596279,2 z `Data/Streaming/route_links.yaml`. [Preflight scen](visual-qa-preflight.log)
- Lider po udostępnieniu scen uruchamia pod heavy `pwsh scripts/visual-qa.ps1 -Scene WorldC_High -Neighbours bialystok-maczka -Pc -BuildTarget Win64 -Tier High -Lighting night -OutputDir <katalog-fazy>` i powtarza dla `clear` i `overcast` przed i po zmianie z identycznymi kamerami, FOV i rozdzielczością. Dla każdej strony szwu zapisuje liczniki głowic, pul i spotów oraz log przejazdu.
