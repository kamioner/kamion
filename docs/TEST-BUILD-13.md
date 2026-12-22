# Testy builda Windows #13 — lista dla właściciela

Stan na podstawie kodu `main` (sesja s25), `docs/12` i wyników pętli — bez uruchamiania Unity w tym zadaniu.
Pełna instrukcja: [docs/owner/JAK-GRAC-PC.md](owner/JAK-GRAC-PC.md). Skrót: README.txt w paczce.
`UNVERIFIED` = niepotwierdzone w gotowym playerze, `WORKING_VALUE` = wartość robocza.

## 1. Jak uruchomić

1. Rozpakuj **cały** zip paczki do zwykłego folderu (nie uruchamiaj gry z wnętrza zipa).
2. Start: `Kamion.exe` (pełny ekran bez ramki) lub `Kamion-okno.cmd` (okno 1600×900, Alt+Enter przełącza).
   Skróty `Kamion-<region>.cmd` (np. `Kamion-dk65-grajewo-05.cmd`) są **tylko dla regionów tej paczki** —
   uruchamiają od razu dany region. `Kamion-korytarz.cmd` = ciągła jazda od Knyszyna ze streamingiem
   sąsiednich kafli (`-stream 1`), gdy paczka zawiera `knyszyn`, `knyszyn-s` i scenę kafla `World_knyszyn-s_Tile`.
3. Windows może pokazać „System Windows ochronił ten komputer” — gra **nie jest podpisana** (docs/12 §3.2).
   Sprawdź sumę SHA-256 zipa z tą od autora, potem „Więcej informacji” → „Uruchom mimo to”. Sumy wszystkich
   plików: `SHA256SUMS.txt`.
4. Gra domyślnie używa **Direct3D 11**; `Kamion-d3d12.cmd` / `Kamion-korytarz-d3d12.cmd` tylko do porównań
   (ADR 0291). Jeśli na D3D12 gra się zamyka — wróć do zwykłego startu i zgłoś.
5. Dokładną wersję rozpoznasz po skrócie zawartości danych („dane” = `contentSha256`): menu **Informacje**
   i pierwsza linia `[BOOT] Kamion … content=…` w `Player.log` (ADR 0276).

## 2. Sterowanie (sprawdzone w kodzie: `Input/DrivingActionCatalog.cs`, tabela `All`)

Klawiatura / pad (układ Xbox lub PlayStation). Zmiana: ekran startowy → **Ustawienia → Sterowanie →
Przypisania klawiszy i pada…** (zapis w `input_bindings.json`).

| Akcja | Klawiatura | Pad |
|---|---|---|
| Gaz / hamulec | W lub ↑ / S lub ↓ | prawy / lewy spust |
| Kierownica | A, D lub ←, → | lewa gałka (poziomo) |
| Hamulec postojowy | Spacja | przycisk dolny (A) |
| D / N / R | 1 / 2 / 3 | lewy (X) / prawy (B) / środkowy lewy (Back) |
| Bieg w górę / dół | E / Q | RB / LB |
| Ręczny / automatyczny | M | brak domyślnego |
| Zwalniacz mocniej / słabiej | X / Z | krzyżak dół / klik lewej gałki |
| Tempomat zjazdu | B | brak domyślnego |
| Kierunkowskazy L/P | , / . | krzyżak lewo / prawo |
| Awaryjne / klakson | H / K | krzyżak góra / klik prawej gałki |
| Wycieraczki (cykl trybów) | U | brak domyślnego |
| Zmiana kamery | C lub Tab | przycisk górny (Y) |
| Kamera cofania (też sama na R) | V | brak domyślnego |
| Okienka lusterek | L | brak domyślnego |
| HUD rozszerzony | I | brak domyślnego |
| Sprzęganie naczepy / podpory naczepy | T / G | brak domyślnego |
| Rozglądanie | — | prawa gałka |
| Menu / wstecz | Esc | Start |

Pełna mapa: **kliknij minimapę** na ekranie jazdy. Kierownica USB: rozpoznawana, ale **bez force feedback**,
profile nieprzetestowane na sprzęcie (UNVERIFIED).

## 3. 5 zleceń do przejechania (krok po kroku)

W buildzie #13 płatne są tylko oferty z `surveyAccepted: true` — dokładnie te 5
(`Gameplay/Resources/Nav/cargo_trips.authored.json`; warunek w `UI/Navigation/NavTrip.cs` `DeliveryAvailable`).
Kwoty to `agreedGrosz` z danych — **WORKING_VALUE** (D102).

| # | Kurs (id) | Odbiór → cel | Region startowy | Ładunek | Kwota |
|---|---|---|---|---|---|
| 1 | `dw669-palety` | magazyn Bacieczki → zakład przy węźle Wiadukt | `dw669-bacieczki` (DW669 — Bacieczki) | Cargo24t | 243,00 zł |
| 2 | `jezewo-materialy` | baza Białystok → skład na południe od Narwi (Tykocin) | `bialystok-industrial-c` (alias „c”) | Gross40t | 445,00 zł |
| 3 | `jezewo-powrot` | Tykocin → baza Białystok | `tykocin` (Tykocin) | Cargo24t | 427,00 zł |
| 4 | `etap2-tam` | magazyn przy węźle Wiadukt → zakład przy DW678 | `dw669-wiadukt` | Cargo24t | 251,00 zł |
| 5 | `etap2-powrot` | zakład przy DW678 → magazyn przy węźle Wiadukt | `dw678-06` (DW678 — Tołcze i Markowszczyzna) | Cargo24t | 246,00 zł |

Kroki każdego kursu (ścieżka w kodzie: `NavStreamFollower` → `FullMapView`/`DispatchBoard` → `DeliveryFlow` → `RampSettlement` → `DeliveryReceiptView`):

1. Uruchom region startowy (`Kamion-<region>.cmd` lub wybór w menu; region wyszarzony = nie ma go w paczce).
2. Podjedź na **plac odbioru** w tym regionie (promień odbioru 28 m) i zatrzymaj zestaw. Musisz mieć
   podpiętą naczepę z wymaganym presetim ładunku — inaczej komunikat „Na tym placu potrzebujesz innego zestawu”.
3. Kliknij minimapę → pełna mapa. Przycisk **Cel trasy** (lewy górny róg) przełącza cele; oferty przewozu
   są pod zwykłymi celami korytarza. Szukaj komunikatu „Dostępna oferta przewozu” i wybierz swój kurs.
4. Jedź za GPS — trasa może przechodzić przez sąsiednie kafle (szwy wg `joins`).
5. Na miejscu docelowym podstaw pod rampę (cofanie z kabiny: V, lusterka L), zatrzymaj zestaw i zaciągnij
   hamulec postojowy (Spacja).
6. Gdy zestaw stoi we właściwej rampie z hamulcem — pojawia się akcja **rozładunku**; potwierdź.
   Dostajesz pokwitowanie, a saldo profilu rośnie o kwotę kursu.
7. Możesz zamknąć grę w trakcie kursu — po restarcie kurs wznawia się (zapis `DeliveryRecovery`).

Uwaga: kursy `etap3-tam` / `etap3-powrot` (i pozostałe etapy) mają `surveyAccepted: false` — w #13 są tylko
zwykłymi celami trasy (karty trasy), **nie** płatnymi zleceniami.

## 4. Co sprawdzić w etapie 3 (DK65 Mońki → Grajewo)

Etap 3 to 23 kafle `dk65-grajewo-01…23` (`Data/build_regions.d67-etap3.json`; etykiety w menu z
`Data/Plans/region_menu.authored.csv`, np. „DK65 — Downary-Plac”, „DK65 — Osowiec-Twierdza”). Sprawdź:

- Start w regionie `monki` (Mońki) i przejazd korytarzem na północ: **szew z Mońkami** na way OSM 98072434
  w (750347,000; 623683,951) — ciągłość pasów, kolizji i wysokości w obie strony.
- **Zjazd na Goniądz (DW670)**, km 8,62, węzeł OSM 1134812140 (kafel 07) — skręt i miejsce na naczepę.
- **Przejazdy kolejowe**: km 9,051 (kafel 07) oraz km 10,528 i 10,562 (kafel 08, węzły 1134826743 / 1124808606).
- **Mosty**: na Biebrzy (way 58806560) i na Kanale Rudzkim (way 440562862) — niweleta, płyty, bariery.
- Skrzyżowanie z **DW665 w Rudzie** (rozdzielone wloty), narożnik kafli 12–14 (szwy ok. (736020; 634111)
  i (736011; 634137)) — bez szczelin w jezdni i kolizjach.
- Streaming sąsiednich kafli w czasie jazdy, GPS na długim kursie, zwykłe cele `etap3-tam` (stacja
  Downary-Plac → magazyn pod Grajewem) i `etap3-powrot` (powrót).
- Każdy szew przejedź **w obie strony**.

## 5. Znane braki (nie ma tego w kodzie — nie obiecujemy)

- Brak podpisu cyfrowego → ostrzeżenie SmartScreen (docs/12 §3.2). Backend skryptów Mono (docs/12 §7).
- Wymagania sprzętowe i cele FPS to **WORKING_VALUE** (D74, docs/12 §4) — niezmierzone na klasach docelowych.
- Ocena wizualna KTL (q8) wyszła **FAIL**: gładkie pola i drogi bez tekstur, pudełkowe wsie, ostre granice
  lasu, płaska woda (HANDOVER 21.12 23:25); poprawki w fali q9, odbiór q9 czeka.
- Płatne zlecenia tylko 5 z sekcji 3; etapy 3–6 jako zwykłe trasy. Wersja na telefon odroczona (D73);
  osobne paczki regionów na PC odroczone (docs/03, etap 7). Brak force feedback na kierownicy.
- Pad i klawisze w gotowym playerze: przypisania zweryfikowane w kodzie i testach, fizyczny pad — UNVERIFIED.

## 6. Jak zgłosić błąd

1. Uruchom `Zbierz-logi.cmd` z folderu gry → na Pulpicie powstaje `kamion-logi-<czas>.zip`
   (`Player.log`, `Player-prev.log`, `diag\`, zrzuty awarii, `system.txt`; nazwa użytkownika/komputera
   zastąpiona `<user>`/`<pc>`). Zrzuty `.dmp` **nie są** anonimizowane — bez nich: `Zbierz-logi.cmd -NoCrashes`.
2. Do zgłoszenia dołącz: identyfikator buildu (menu **Informacje** lub linia `[BOOT] … content=…`),
   dokładne kroki, co miało być / co jest, zrzut ekranu lub nagranie, godzinę zdarzenia.
3. Wyślij ręcznie — gra **nic sama nie wysyła** (Unity Cloud Diagnostics wyłączone, docs/12 §6).
   Logi ręcznie: `%USERPROFILE%\AppData\LocalLow\woogitsugames\Kamion\Player.log`; awarie:
   `%TMP%\woogitsugames\Kamion\Crashes`.

---
Źródła: `dist/windows/README.txt.in`; `docs/12_DYSTRYBUCJA_PC.md` §2–§6; `game/Assets/_Project/Input/DrivingActionCatalog.cs` (tabela `All`, domyślne przypisania); `game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:918` (Esc); `game/Assets/_Project/Gameplay/GameBootstrap.cs:229-248` (menu regionów, wyszarzanie); `game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json`; `game/Assets/_Project/UI/Navigation/NavTrip.cs:71-103,154-159` (warunki oferty i odbioru); `game/Assets/_Project/Gameplay/DeliveryFlow.cs:8-9` (etapy kursu); `game/Assets/_Project/UI/Skins/DeliveryReceiptView.cs` (rozładunek/pokwitowanie); `Data/Plans/d67-etap3/PLAN.md` (punkty odbioru etapu 3); `Data/build_regions.d67-etap3.json`; `docs/owner/JAK-GRAC-PC.md`; HANDOVER.md (21.12 23:25).
