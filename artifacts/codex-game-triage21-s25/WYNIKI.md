# Fala 21 gry · 15.12.2026

Gałąź codex-game-triage21-s25, baza 56d07bfd7, karty 2b4244c0c. Według dyspozycji 00:20 obowiązuje docs/owner/BACKLOG-S24.md. Z 45 pozycji fala 20 zajęła B-501–515. Z pozostałych 30 wybrano 10, po ich odbiorze zostanie 20. S24 nie jest wyczerpany. Brak podstaw do uruchomienia S25 lub uzupełniania fali do 15 zablokowanymi kartami.

## Kolejność dla lidera

Najpierw zleć B-516 i B-518. Pozostałe pięć kart pierwszej grupy może ruszyć równolegle. Druga grupa czeka na scalenie i odbiór wskazanego poprzednika.

| Grupa | Karta | Warunek i punkt odniesienia |
|---|---|---|
| 1 | [B-516 maczka](zadania/maczka.md) | B-501–504 i B-415 · PrefetchWindow, RouteHorizon, LoadCommitments, TileRetryGate i PortalReserve |
| 2 | [B-517 nawrot](zadania/nawrot.md) | B-402–403 oraz scalenie B-516 · AxleResidency i BranchDemand, promocja przez RoutePrefetch |
| 1 | [B-518 katalog](zadania/katalog.md) | B-418 i ADR 0235 · Wave19VillageNetworkTests, bez migracji formatu D104 |
| 2 | [B-520 aktywacja](zadania/aktywacja.md) | scalenie B-516 · osobny punkt aktywacji RoutePrefetch |
| 1 | [B-527 brama](zadania/brama.md) | B-309 i syntetyczny plan wsi · TruckBayFit, bez generowania wsi |
| 1 | [B-534 zjazd](zadania/zjazd.md) | B-318 i tor F · Wave16ManifestLoadTests, adapter testowy bez zmian AmtController |
| 1 | [B-535 przewod](zadania/przewod.md) | tor F i długości z danych WORKING_VALUE · Pneumatics, zachować kaskadę |
| 1 | [B-536 podpory](zadania/podpory.md) | B-077 i tor F · CombinationModel, regresja kontaktu po B-077 |
| 1 | [B-539 wiadukt](zadania/wiadukt.md) | syntetyczna makieta piętrowa · AmbientAudio, bez zależności od ruchu |
| 2 | [B-545 gps](zadania/gps.md) | RoutePlanner i scalenie B-518 · porównanie z pełnym wyszukiwaniem, bez zmian widoków D105 |

B-516 jako jedyna zmienia WorldStreamer. Przed rozdzieleniem B-517 i B-520 sprawdź oba punkty rozszerzenia także razem w próbie zawrotu z zaległą aktywacją. B-534 kończy się odbiorem modelu na torze. Wpięcie do gry należy do lidera ze względu na rezerwację AmtController.cs przez B-326.

## Odłożone pozycje

- B-519 wymaga decyzji o podziale pakietów. D104 dopuszcza prototyp, pozostawia bieżący format do czasu jego oceny.
- B-521 i B-523–526 czekają odpowiednio na zasady łączenia historii, częściowych wydań, ważenia, chłodni oraz dozowania i zaokrągleń. D102 określa PLN, stałą cenę z danych, próg 3 opłaconych dostaw, jedną firmę na profil i północ symulacji. Nie rozstrzyga tych kwestii. Przed B-526 sprawdzić też B-333.
- B-522 ma QuoteArchive i OfferMargin, brakuje FuelLedger z B-322. B-544 ma SaveCohort, brakuje DeliveryRecovery z B-320. Zweryfikowano według kart koszt.md i wznowienie.md fali 16. Sam DeliveryReceipt opisuje wypłatę.
- B-528–533 czekają na dalsze etapy AI. W Gameplay/Traffic są TrafficTick, TrafficProfiles, FollowingController, BayQueue i TrafficRoute. D103 dopuszcza start na scenach próbnych. B-528 wymaga AI-05–09, B-529 również AI-21–22 i B-516, B-530 wymaga m.in. AI-15–16, B-531 AI-13 i 20, B-532 także zgody na awarie i AI-23–24, B-533 m.in. AI-25. B-540 czeka na B-533.
- B-537 i B-538 wymagają odpowiednio B-330 i B-329, odłożonych w triage17. Same RainTransition i SolarClock nie potwierdzają integracji.
- B-541–543 czekają na zależności UI z S24, odpowiednio UI-02/06/16, UI-01–02/08–10 i UI-08–09. D105 rozstrzyga wybór skórek, domyślną jest Dyspozytornia, alternatywą List przewozowy. Przed B-543 potwierdzić treść HUD.

## Kontrola

W zadania/ było 0 kart, jest 10. Po wyłączeniu zapisu AmtController.cs z B-534 pozostało 45 unikalnych ścieżek, w tym 40 nowych z meta i 5 istniejących plików C#. Porównanie z 15 kartami fali 16, 18 UI i 25 AI dało 0 kolizji zapisu. STATUS.md to dziennik każdej gałęzi, przy scalaniu zachować wpisy. Dowody rozdzielone nazwami g21.

Wynik na pierwszym planie — 77 passed in 78.74s. Polecenie z katalogu worktree

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Wyłącznie Markdown. Bez implementacji, importu, Unity i visual-qa. Obraz gry bez zmian. Testy GIS dotyczą regresji budżetów, odbiór funkcji nastąpi po realizacji kart.
