# B-014 · Sylweta dachu przy Andersa

S (WORKING_VALUE) · Regresja po imporcie · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Dla C 6_6 dodaj test widoczności masztu, bębnów i klimatyzatorów w kolejnych LOD. Użyj obwiedni dachu i układu M57 jako odniesienia. Ogranicz zakres do dachu.

Dostarcz wykonywalną regresję PlayMode. Błąd zawartości zgłoś liderowi z identyfikatorem obiektu.

## Pliki do zapisu

- `game/Assets/_Project/Tests/PlayMode/B014IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B014IntegrationTests.cs.meta`

## Odbiór

Test wykrywa przesunięcie podstawy masztu na kopii instancji, przechodzi dla poprawnego układu. Pokaż sylwetę z dojazdu bez odłączonych bębnów. Nie zmieniaj materiałów B-013.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b014-maszt`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B014IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b014-maszt/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
