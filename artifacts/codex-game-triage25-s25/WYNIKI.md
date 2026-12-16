# Fala 25 · wynik 15.12

Gałąź codex-game-triage25-s25, baza 625905a21, karty c366f9f59. Obowiązuje dyspozycja z 20:55.
Porównanie nagłówków zadania/*.md fal 23–25 z docs/owner/BACKLOG-S25.md daje B-601–630 po jednym wystąpieniu. Pokrycie kartami wzrosło z 20/30 do 30/30. Pozostało 0 do przydziału. Stan wdrożenia jest osobną kwestią.
Zmiany obejmują 10 kart w zadania/, STATUS.md, WYNIKI.md oraz docs/owner/BACKLOG-S26.md z 30 propozycjami B-701–730.

## Kolejność dla lidera

Wszystkie grupy mogą startować równolegle z podanej bazy. Kolejność zalecana przy ograniczonej liczbie slotów.

1. B-616 bajty i B-620 ogrodzenie korzystają z istniejących narzędzi tilelab i parcels przez wgpy. B-608 firma wymaga DeliveryReceipt i EditMode. Podłączenie historii do produkcyjnego zapisu pozostaje osobnym krokiem.
2. B-624 wpis (M16), B-628 blad (M01), B-626 klawiatura i B-627 waluta (M12) wymagają istniejących skórek. Wspólny M12 tylko do odczytu. B-630 ostrzezenia używa HUD i wymaga rzeczywistych ujęć do oceny wizualnej.
3. B-621 znak i B-622 anulowanie używają odpowiednio BuildingJobs i TileScheduler. Pomiar pamięci planować bez innych obciążeń. Wyniki na makiecie nie przesądzają o migracji. D103 wyczerpano w falach 23–24.

Sprawdzono 22 unikalne, nieistniejące ścieżki zapisu wraz z meta. Szukanie nazw plików w 97 kartach codex-{ui-skorki,ruch-ai-plan,swiat-runtime,game-triage16,game-triage23,game-triage24}-s25 dało 0 trafień. Istniejące moduły pozostają tylko do odczytu. STATUS.md dopisywany w osobnych worktree wymaga zebrania przy integracji. Dowody mają osobne katalogi g25-*-s25.
Tylko dokumenty. Bez uruchamiania Unity, visual-qa, budżetów GIS i implementacji kart. D106 obejmuje w S26 jedynie kontrole odczytu.
Lider po integracji może przejrzeć kolejkę poleceniem `Get-ChildItem artifacts/codex-game-triage25-s25/zadania/*.md | ForEach-Object { Get-Content $_ -First 1 }` i przydzielić osobne worktree.
