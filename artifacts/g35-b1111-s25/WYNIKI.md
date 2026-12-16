# B-1111 — dostęp klienta do nowych ofert

Gałąź codex-g35-b1111-s25 startowała z 630693abc, potomka c250c424d. Kontrakt ClientUnlockEvidence bez zmian.

## Odtworzenie
`dotnet run --project artifacts/g35-b1111-s25/proba`

SDK 10.0.404 kopiuje DeliveryLedger, ClientUnlockEvidence i ClientMilestoneChange do obj projektu próby przed kompilacją. Bez atrap silnika. Program tworzy w pamięci rzeczywiste Snapshot i Delivery z syntetycznymi płatnościami. NUnit korzysta z publicznych operacji rejestru na pliku tymczasowym.

## Wynik offline
Dane próby WORKING_VALUE. Profil P, klient A, dostawy 1–4 po 1 PLN w kolejności zapłat, próg 3.
- Przed zmianą (baza.log) model podawał osobne stany. Po 2 zapłatach Remaining 1 i brak ID, po 4 Remaining 0 i ID 00000003-0000-0000-0000-000000000000. Przy progu 0 brak ID. Model nie wyliczał zdarzeń.
- Po zmianie (proba.log) na tych samych stanach Compare zwróciło 1 zmianę dla A z ID trzeciej dostawy. Po 0 zmian dla nowego klienta, progu 0, powtórzenia 4→4, innego profilu, zmiany progu, 1→2 i 4→2. PASS 8/8.
- Budżety GIS (gis.log) 77 passed w 126,46 s. Komenda w STATUS.md.

## Pliki i odbiór
- game/Assets/_Project/Gameplay/ClientMilestoneChange.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1111Tests.cs i .meta
- artifacts/g35-b1111-s25/ zawiera STATUS.md, WYNIKI.md, baza.log, proba.log, gis.log i proba/{Program.cs,proba.csproj}.

Wywołujący przekazuje zgodne z mapami profile i progi oraz klucze klientów porównywane ordinalnie. Po porównaniu bieżąca mapa staje się poprzednią. Funkcja bezstanowa zwróci ten sam wynik dla ponownie przekazanej identycznej pary 2→4. Bez zapisu, integracji widoków i zmian scen. Unity, EditMode oraz visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B1111Tests podczas zbiorczego odbioru fali 35.
