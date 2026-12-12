# B-212 · Doczytanie drogi za krótkim odcinkiem

M · Po reprodukcji · codex-g5-wiadukt-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-212 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Na podstawie Data/Plans/d67-etap8/przejazd.csv i ADR 0235 zbuduj syntetyczny przejazd przez 17. Przy opóźnionej aktywacji popraw kolejność żądań sąsiadów, jeśli polityka zbyt wcześnie zwalnia potrzebny odcinek.

## Pliki do zmiany

- `game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs`
- `game/Assets/_Project/Tests/EditMode/WorldStreamingPolicyTests.cs`

## Kryterium odbioru

Pokaż ślad Load, Ready i Unload w obu kierunkach oraz przy zawróceniu. Trzy wymagane odcinki współistnieją w oknie przejazdu przy zakładanym czasie ładowania. Przy przekroczeniu czasu niedostępny wylot pozostaje zamknięty. Zachowaj limit rezydentów.

Jeśli próba przechodzi na bazie, utrwal ją jako regresję i dołącz ślad. Nie zmieniaj zachowania bez wykazanego błędu.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-wiadukt-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-wiadukt-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
