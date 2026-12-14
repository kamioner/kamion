# g19-nabial-s25 · B-420 · Łańcuch chłodniczy

Fala 19 · M (WORKING_VALUE). Cel gracza — Przewieźć nabiał z Sokółki do magazynu w Bielsku Podlaskim.
Zależności S23 — B-408, katalog fikcyjnych firm. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Gameplay/DeliveryFlow.cs`. Poza listą zapisu tylko odczyt.
W próbie z CompanyDirectory i DockModes powiąż ID nadawcy, odbiorcy i stanowiska. Sprawdź błędną naczepę, sklep oraz powtórzenie przyjęcia. Zapisz stan kontraktu i liczbę rozliczeń po każdym zdarzeniu. Relacja handlowa jest UNVERIFIED.
D102 obowiązuje w całości. Jeden profil to jedna firma. Rozliczenia w PLN, stała cena paliwa z ustawień, nowe oferty po trzech opłaconych dostawach klienta, raport o północy symulacji. Parametry w danych.
Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DeliveryFlow.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19ColdChainTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19ColdChainTests.cs.meta`

## Odbiór
Połącz Sokółkę A i Bielsk B w próbny kontrakt. Tylko wydanie palet do chłodni i przyjęcie przy doku magazynu zamykają obieg. Sklep obok odrzuca dostawę.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-nabial-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-nabial-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-420 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-nabial-s25/WYNIKI.md. Bez push i scalania.
