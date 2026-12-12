# B-146 — ochrona przypisań z przyszłej wersji
Gałąź codex-g2-nowsze-przypisania-s25, baza 49e99845a490cd856d6cfcef67fd4998707821a0, regresja d5b17d6b5, poprawka 6f8500d97, porównanie d35718b99.
Zmieniono game/Assets/_Project/Input/InputBindingsStore.cs i dodano game/Assets/_Project/Tests/EditMode/FutureBindingsTests.cs oraz .meta. Pozostałe pliki to dowody w artifacts/s25-g2-nowsze-przypisania.
Przyszła koperta zachowuje dodatni numer wersji typu Int32 i surowe nieznane wartości. RenameActions pozostaje bez zmian. B-147 z obsługą dowolnych odstępów nie było w bazie, przy integracji zachować osobny patch.
Próba plikowa .NET na Windows używa rzeczywistego Store i UserJson oraz atrapy domyślnego PadKeyboardFeel. Pliki before/after-0 to wejście, -1 i -2 to kolejne zapisy.
Przed poprawką schemat 42 → 1 → 1, liczba kluczy 9 → 6 → 6. Zniknęły extra, items i label.
Po poprawce schemat 42 → 42 → 42, klucze 9 → 9 → 9 bez duplikatów. Tylko keySteerScale zmienia się z 1 na 1,25 i 1,5.
Zachowano extra.id 9007199254740993, tablicę z null i obiektem, tekst z cudzysłowem i dokładny overrides. Historyczne bindings migrują do schematu 1.
Powtórzenie z katalogu worktree — pwsh artifacts/s25-g2-nowsze-przypisania/probe.ps1 after oraz pwsh artifacts/s25-g2-nowsze-przypisania/compare.ps1
EditMode Win64 2/2 PASS (tests/*.xml, editmode.log, wyciąg logs/), cztery bramki GIS 77/77 PASS w 181,79 s (gis.log). Slot heavy zwolniony, brak zmian ustawień.
UNVERIFIED — osobny gracz Win64 oraz VQA High clear/overcast przed i po. Brak Tractor4x2_TRAKT.prefab w worktree, brak PNG do oceny.
Lider po sprawdzeniu PHONE_RUN w kompletnym projekcie — pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-nowsze-przypisania
Następnie sprawdzić dwa zapisy w graczu, wykonać VQA na obu rewizjach i w finally zwolnić slot przez pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-nowsze-przypisania
