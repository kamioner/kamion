# g19-oferty-s25 · B-438 · Porównanie na mapie

Fala 19 · M (WORKING_VALUE). Cel gracza — Porównać oferty w PLN bez zamykania mapy.
Zależności S23 — B-424, ADR 0283. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `UI/Navigation/FullMapView.cs`. Poza listą zapisu tylko odczyt.
Po scaleniu B-424 dodaj osobny panel przy FullMapView na makiecie. Przekazuj wyniki OfferMargin przez adapter w Gameplay. Bez zależności UI od Gameplay. Sprawdź przejścia między ofertami z wynikiem dodatnim, ujemnym i nieznanym oraz zwrot fokusu do mapy.
D102 obowiązuje w całości. Jeden profil to jedna firma. Rozliczenia w PLN, stała cena paliwa z ustawień, nowe oferty po trzech opłaconych dostawach klienta, raport o północy symulacji. Parametry w danych. Zachowaj kontrast i fokus według ADR 0283 na 16:9 i 32:9.
Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/MapOffers.cs`
- `game/Assets/_Project/Gameplay/MapOffers.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave19MapOffersTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19MapOffersTests.cs.meta`

## Odbiór
Wyświetl osobno przewidywany wynik i zapłatę. Zmień ofertę klawiaturą i padem. Przy braku estymaty usuń poprzedni wynik, zachowaj zapłatę i fokus.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-oferty-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-oferty-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-438 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-oferty-s25/WYNIKI.md. Bez push i scalania.
