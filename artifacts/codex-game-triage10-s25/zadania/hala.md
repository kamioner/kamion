# B-044 · Hala widziana od strony drogi

S (WORKING_VALUE) · Regresja po imporcie · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Dla P11-094 w Dojlidach 5_3, 6_2 i 6_3 dodaj kontrolę ciągłości cokołu i wysokości łącznika przy przełączaniu sąsiednich fragmentów sceny.

Dostarcz wykonywalną regresję PlayMode. Błąd zawartości zgłoś liderowi z identyfikatorem obiektu.

## Pliki do zapisu

- `game/Assets/_Project/Tests/PlayMode/B044IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B044IntegrationTests.cs.meta`

## Odbiór

Porównaj profil z NMPT i 16 pasami według B-044. Obniżony łącznik pozostaje widoczny, cokół nie urywa się na styku. Próba z wyłączonym fragmentem wykazuje lukę.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b044-hala`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B044IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b044-hala/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
