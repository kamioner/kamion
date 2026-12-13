# B-013 · Pasma elewacji przy Andersa

M (WORKING_VALUE) · Korekta po reprodukcji · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Na imporcie C 6_6 sprawdź przypisanie atlasu SE i szczytu SW względem ADR 0190. Rozdziel wpływ cienia od albedo. Popraw błędne przypisanie tylko dla tych powierzchni.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/World/Import/WorldPbrMaterials.cs`
- `game/Assets/_Project/Tests/PlayMode/B013IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B013IntegrationTests.cs.meta`

## Odbiór

Podaj mediany jasności pasm i ściany w jednakowym świetle, obok referencji. Zachowaj oliwkowy szczyt SW i odrębne pasma SE bez zmiany ekspozycji sceny.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b013-pasma`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B013IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b013-pasma/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
