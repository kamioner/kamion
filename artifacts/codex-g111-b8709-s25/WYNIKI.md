# WYNIKI — codex-g111-b8709-s25 · B-8709 Przerwy w rejestracji (DairyHaulProbe)

Gałąź: `codex-g111-b8709-s25` · Fala 111 · S106 · Decyzje: D102–D107 (D107: testy offline, zbiorczy odbiór Unity w XML).
Unity NIE uruchamiano — EditMode/PlayMode do zbiorczego odbioru fali: **Unity UNVERIFIED**.

## Zapis poza własnym STATUS.md
- `game/Assets/_Project/Gameplay/DairyHaulProbe.cs` (+`.meta`, GUID `4dc723a392c54e9baf397d84af2e655d`)
- `game/Assets/_Project/Tests/EditMode/B8709Tests.cs` (+`.meta`, GUID `a07dc768519e41ffb034281e9a57908c`)

## SHA-256 kodu
| Plik | SHA-256 |
|---|---|
| `game/Assets/_Project/Gameplay/DairyHaulProbe.cs` | `3db40b0e5e08ee9a79d99953207021ef1442b81cc1da15a0aef73392bc200fc7` |
| `game/Assets/_Project/Gameplay/CargoFit.cs` (tylko odczyt) | `4fa1a2227879b8e47793cab1c7c4b1cf966fd2a088d20435b695762da90da174` |
| `game/Assets/_Project/Tests/EditMode/B8709Tests.cs` | `70f483c2213f75d24d96050d0ef02e9d58f4c41f41edd83bad5bbbfe3e541e30` |
| `artifacts/codex-g111-b8709-s25/proba/DairyHaulProbe.cs` (kopia) | `3db40b0e…fc7` — identyczna jak źródło |
| `artifacts/codex-g111-b8709-s25/proba/CargoFit.cs` (kopia) | `4fa1a222…a174` — identyczna jak źródło |
| `artifacts/codex-g111-b8709-s25/proba/Program.cs` | `d54df0e45d773e28de25af1683c3590ed4539d49a8945a7eaf6a3dfeaa027623` |

## Komendy (wszystkie w tym worktree, foreground)
```
dotnet run --project artifacts/codex-g111-b8709-s25/proba -c Release
dotnet build artifacts/codex-g111-b8709-s25/proba -c Release -warnaserror
sha256sum game/Assets/_Project/Gameplay/DairyHaulProbe.cs game/Assets/_Project/Gameplay/CargoFit.cs game/Assets/_Project/Tests/EditMode/B8709Tests.cs
```
Pełny log: `artifacts/codex-g111-b8709-s25/proba-log.txt`.

## Wyniki przed / po
- Przed: pliki `DairyHaulProbe.cs` / `B8709Tests.cs` nie istniały (`git status` czysty, brak w repo).
- Po: kompilacja .NET 10.0.404 — **0 błędów, 0 ostrzeżeń** (`-warnaserror`); proba offline — **PASS, 62/62 asercji**, exit 0.

## Dane fikcyjnego scenariusza (WORKING_VALUE, minuty symulacji ciągłej)
- Kurs typowy: `[100, 160)`, dopuszczalna przerwa 10, pomiary `{100, 118, 130, 150}` → odstępy 18/12/20/10; przekroczone: `[100,118)`, `[118,130)`, `[130,150)`; największa `[130,150)` = 20; werdykt `Infeasible`.
- Granica: bez pomiarów `[0, 90)` przy limicie 120 → jeden odstęp 90, `Feasible`; przy limicie 89 → `Infeasible`.
- Granica: odstęp równy limitowi (15 = 15) nie jest przekroczeniem; remis największej przerwy → najwcześniejsza.
- Poza oknem: pomiary `{5, 60, 200}` dla kursu `[50, 80)` nie rozcinają; cofnięcie `{7, 3}` → `InvalidData`; równe `{3, 3, 7}` OK.
- Błędne dane: `from<0`, `until<=from`, `maxGap<0`, `readings=null` → `InvalidData` bez wyniku.
- CargoFit: `null` → `Unknown`, bit 8 → `Unknown`, `None`/`Pallets`/`Refrigeration`/`6` przy wymaganych `Pallets|Refrigeration` → `Incompatible`; wszystkie bez wyniku.

## Testy
- Pełna nazwa klasy: `Game.Tests.EditMode.B8709Tests` (NUnit EditMode, `game/Assets/_Project/Tests/EditMode/B8709Tests.cs`).
- Liczba przypadków: **8 metod testowych** (7 z nich parametryzowane: `EquipmentFirst` 6 przypadków, `BadCourseRange` 5 przypadków) → **13 przypadków NUnit** razem; równoważne asercje offline: **62/62 PASS**.
- Zakres: dokładny wynik typowy, próba graniczna (bez pomiarów / odstęp = limit), błędne dane (cofnięcie czasu, zakresy, null), trzy werdykty CargoFit, powtarzalność (brak mutacji wejścia).

## Co nie zostało zrobione
- Unity nie uruchomiono (D107) — EditMode zbiorczy odbiór fali: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` → XML w `artifacts/tests/`. Unity **UNVERIFIED**.
- Brak zmian w `ProjectSettings/`, `Packages/`, asmdef; brak UI/scen/zapisu gry; integracja osobno.

## Następny krok dla lidera
`git merge --no-ff codex-g111-b8709-s25`, potem zbiorczy EditMode razem z resztą fali 111.
