# Zapis i rozliczenie kursu • codex-zapis-kursu-naprawa-s25
Kod do e40b087aff. Wszystkie pięć ścieżek potwierdzono w kodzie. Unity i player UNVERIFIED.

- 2. Inspect pod blokadą ponownie odczytuje profil ze znacznikiem dispatch.active. Anuluje tylko ostatni osierocony wpis bez wypłaty przy braku pierwszego checkpointu lub poprzednim zamkniętym kursie. Nie rekonstruuje ceny. Uszkodzony checkpoint, inny właściciel lub kilka otwartych kursów blokują naprawę.
- 7. Checkpoint przechowuje rzeczywisty dostępny kafel, flagę offRoute i ostatni odcinek. Zapis po zmianie kafla, etapu, na żądanie i co 30 s (WORKING_VALUE). Poza dostępnymi kaflami pozostaje ostatni zapis.
- 8. Zmiana ceny katalogowej nie blokuje wznowienia. Rampa używa groszy z warunków przyjęcia. Test PlayMode zmienia 123 na 999 i oczekuje 1,23 PLN (WORKING_VALUE).
- 11 i 12. Po płatności adapter ponawia zdjęcie ładunku po zatrzymaniu właściwego zestawu i pokazuje wpis z księgi. Istniejący panel w pobliżu rampy wskazuje ustawienie, obrys, ruch, hamulec lub naczepę. Zasięg równy sumie długości rampy i naczepy jest WORKING_VALUE.

## Pomiary
Próba .NET 10 na rzeczywistych plikach księgi i checkpointu w oddzielnych procesach. Zastępcze Vector3 i System.Text.Json zamiast Unity. Przed zmianą 2/2 Invalid po zapisie księgi (kod 3a610a9659 z dodatkowym polem testowym offRoute). Po zmianie 0/2 Invalid, odpowiednio Missing i Allowed. Dwa odczyty po każdym z 4 etapów (znacznik, księga, checkpoint, wypłata) dla 2 firm, 16/16 PASS. Ponowna wypłata zwraca AlreadyPaid. Syntetyczna księga v1 → v2 → v3 dała 100,00 → 101,23 → 101,23. Nie symulowano awarii wewnątrz atomowej wymiany pliku.
Budżety GIS 77/77 w 136,95 s. Dowody w katalogu raportu głównego obejmują before.log, after.log, legacy.log, budget.log, ktl-status.txt i źródła próby. git diff --check czysty.
Zmiany w Gameplay/{DeliveryRecovery,DeliveryResumeAdapter,NavStreamFollower,DeliveryDockAdapter,RampSettlement}.cs, UI/Skins/DeliveryReceiptView.cs, Tests/PlayMode/{Petla07Tests,NavTripTests,Wave16RampSettlementTests}.cs, STATUS.md i WYNIKI.md.
Sprawdzono gałąź codex-petla-odbior3-s25. Wspólne pliki adaptera i widoku, git apply --check z kontekstem -U1 przechodzi, pełny kontekst koliduje obok walidacji stawki. Lider powinien zachować etykietę odbioru i kwotę z zapisu. Bez scalenia i push.

## Następny krok lidera
cli.status codex-ktl-q9-wydajnosc-s25 nadal bez exit. Bez Unity, kompilacji gry, PlayMode i PNG High clear/overcast przed i po. UNVERIFIED także postój na pochyłości i odtworzenie objazdu w grze. Po exit zająć slot poleceniem pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-zapis-kursu-naprawa-s25, uruchomić pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter "Petla07Tests;NavTripTests;Wave16RampSettlementTests;DeliveryLedgerTests", wykonać visual-qa i zwolnić slot przez -Release.
