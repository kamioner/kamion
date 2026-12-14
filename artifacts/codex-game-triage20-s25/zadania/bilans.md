# g20-bilans-s25 · B-508 · Odróżnić w księdze wydatek sprzed północy od późniejszej korekty

Fala 20 · M (WORKING_VALUE). Cel gracza — Odróżnić w księdze wydatek sprzed północy od późniejszej korekty.
Zależności S24 — D102, syntetyczny dziennik. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/DeliveryLedger.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Użyj kopii zdarzeń gotówkowych ze znakiem i znacznikiem czasu symulacji. Udokumentuj saldo oczekiwane i odczytane. Korekta to próbka audytu, bez mechaniki kar ani zmiany księgi.
D102 obowiązuje. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych. Bez zapisu do profilu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CashReconciliation.cs`
- `game/Assets/_Project/Gameplay/CashReconciliation.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24CashReconciliationTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24CashReconciliationTests.cs.meta`

## Odbiór
Porównaj saldo otwarcia i zamknięcia z podpisanymi zdarzeniami PLN oraz ich ID. Dla dwóch dni z korektą w drugim wskaż dzień i kwotę rozbieżności po usunięciu korekty. Duplikat zgłoś oddzielnie. Tylko odczyt.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-bilans-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-bilans-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-508 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-bilans-s25/WYNIKI.md. Bez push i scalania.
