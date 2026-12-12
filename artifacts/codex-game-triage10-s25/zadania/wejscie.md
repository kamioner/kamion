# B-056 · Wejście przy Kuronia 2

S (WORKING_VALUE) · Regresja po imporcie · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Dodaj kontrolę projekcji wejścia, daszku i krawędzi hali dla kuronia2_front w Dojlidach 4_2. Użyj P11-005 i odświeżonej pozy kamery. Oddziel błąd pozy od błędu bryły.

Dostarcz wykonywalną regresję PlayMode. Błąd zawartości zgłoś liderowi z identyfikatorem obiektu.

## Pliki do zapisu

- `game/Assets/_Project/Tests/PlayMode/B056IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B056IntegrationTests.cs.meta`

## Odbiór

Zapisz współrzędne punktów na obrazie i różnice względem referencji. Test reaguje na przesunięcie kamery na kopii. W kadrze z kabiny widać ościeża i daszek, hala nie zasłania frontu.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b056-wejscie`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B056IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b056-wejscie/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
