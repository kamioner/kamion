# codex-wyplata-player-s25 · 23.12.2026

**Werdykt dla #13 — oba kursy działają w Win64 High. Zgoda na publikację warunkowa.** Wspólny komplet danych wymaga włączenia poprawionego DW669 i ponownego importu DW678-04. Pozostają długie zatrzymania obrazu i trudne manewry. Przejazd nowego gracza bez znajomości trasy UNVERIFIED.

## Wynik na jednym profilu

Seria p42–47, main 6d665b4375 scalony do c4344e3599, testowy player 113fa8df1849. Win64, D3D11 High, GTX 1070, 1280×720, limit 60. Każdy numer oznacza osobny proces. Domyślne punkty odbioru, bez route_s, bez teleportów i edycji zapisu. Sonda wybierała ofertę przez nawigację, sterowała kierownicą, pedałami, wybierakiem i postojowym, uruchamiała przycisk UI oraz logowała i zamykała aplikację. Zapis i ekonomia gry. Własne tory manewrów i cofania WORKING_VALUE, m.in. skorygowany uskok toru nawigacji przy słupku w p29. Bez testera za kierownicą.

| Kurs | Zapis po 3/6 granic | Po restarcie i 6/6 | Restart po wypłacie | Czas przybliżony | Min. FPS w oknach DIAG podczas kursu | Najdłuższa klatka sondy |
|---|---|---|---|---|---|---|
| etap2-powrot | p42, 5063,7 / 10117,3 m | p43, 0 → 246 PLN | p44, 246 PLN | 34 min 38 s | 32,9 | 6,929 s |
| etap2-tam | p45, 5449,1 / 10889,4 m | p46, 246 → 497 PLN | p47, 497 PLN | 34 min 20 s | 35,6 | 0,839 s |

Położenie w DW678-03 przed i po wznowieniu odpowiednio (−120,54, 648,39) i (189,03, 931,97). Suma czasu rzeczywistego od pierwszej próbki Driving do ostatniej przed zamknięciem i od pierwszej po wznowieniu do wpisu wypłaty. Próbki co około 2 s, bez przerwy między procesami. Dystans to postęp sterownika, bez dodatkowego cofania. Minimum DIAG od wpisu leg do wypłaty lub zamknięcia. Z rozruchem odpowiednio 0,3 i 0,4 FPS. Średnia okna maskuje pojedyncze przycięcia. W p42–51 brak wpisów Exception, error, Crash!!! i Assertion failed. P43 odnotował kontakty z asfaltem i stalą z zerowym raportowanym impulsem. Wcześniejszy p14 miał awarię odczytu sceny po zmianie serializowanego pola sondy, usuniętą w kolejnej próbie. W p40 kontakt naczepy z zaporą podczas odtwarzania zapisu na samym szwie. P42 i p45 zapisywały w połowie dystansu, ryzyko zapisu na granicy nadal wymaga testu.

## Dwa błędy świata

1. DW669-wiadukt, chunk_4_5, łącznik w646816248. Stary zestaw kontakt-plac, p6 (94,96, −284,02), p8 (95,98, −279,15), HUD 250 m. Pomiary GLB na dokładnej osi grafu od (89,798, −296,555) do (99,690, −274,108) dały 16,835 m bez collision_asphalt oraz dwa przecięcia collision_curb, przy z około −292,6 i −277,4. Generator scalał trzy węzły. Tor prowadził po brakującej jezdni. Po istniejącej poprawce źródłowej placu w overrides.yaml brak 0 m, przecięć 0, minimalny odstęp osi 2,625 m. P9 przejechał tor p7 z tego samego zapisu. Precyzyjny impuls p8 UNVERIFIED. Dane w axis.txt, axis.py, p8/stop.png i plac-hash.txt.
2. DW678-05 przy północnej granicy, p31. Kontakt Closure_19_secondary na (230,68, 5,49, −1062,78) w układzie świata próby mimo Ready. Droga w556063115 przecina DW678-04 od granicy wschodniej do południowej. Brakowało drugiego klucza 772126.969/584959. WorldEdgeBuilder zapisuje oba końce w graphCuts, zachowuje dotychczasowe rozmieszczenie fizycznych zapór. Bez obchodzenia kontroli par. Wersja pośrednia dodawała drugą zaporę, powodowała 6 regresji StartClearance. Po korekcie i ponownym imporcie 0 regresji w uruchomionym zestawie, przejazd p48.

## Plac oraz HUD

DW669 wymaga przygotowania nawrotu poza samym dokiem. Zestaw przejechał pętlą drogową, po czym cofał do magazynu. Na DW678-06 wjazd tyłem wymaga ustawienia zestawu na drodze, a przy odbiorze widać wyraźny przechył kabiny. Miejsce pozwala ukończyć oba manewry. Margines dla człowieka UNVERIFIED. W udanej serii ani razu nie zarejestrowano „Zawróć”. Przy 37–40 m HUD podaje kierunek zegarowy i „Jedź do rampy”, bez miejsca nawrotu i toru cofania. Gracz bez wcześniejszego rozpoznania może minąć miejsce przygotowania manewru.

Journey.cs usuwa fałszywą „Jazdę swobodną” przy aktywnym doku bez nazwy trasy. NavText.cs precyzuje cofanie przy przeciwnej orientacji. MiniMapView.cs i FullMapView.cs używają etykiety „Rampa” zamiast polecenia jazdy, które utrzymywało się nawet przy aktywnym potwierdzeniu. Obejrzano PNG High w clear i overcast, zestawienia final-return.jpg, final-tam.jpg, final-check.jpg oraz qa1.jpg. P48 ready.png pokazuje jeszcze komunikat zatrzymania, potwierdzenie dokumentują log i pokwitowanie. P50 ready.png pokazuje przycisk. To kontrola z kamery gracza, bez osobnego renderu visual-qa.ps1. Pełny przejazd w każdej pogodzie oddzielnie UNVERIFIED.

## Końcowa weryfikacja

Czysty build e851367f52, content 74bc5d44eb6b, 0 błędów i 9 ostrzeżeń. Lokalnie artifacts/win/kamion-0.1.0-e851367f52-regions/Kamion.exe. Po zmianie etykiety i ograniczeniu poprawki szwu do graphCuts powtórzono drugie połowy na oddzielnej kopii tego buildu z testowym Game.Gameplay.dll. P48–49 overcast tam 497 PLN, p50–51 clear powrót 246 PLN po restartach. Minimum okna DIAG podczas jazdy 15,6 i 20,5 FPS. Maksymalne czasy klatek 19,210 i 9,837 s. Wpływ sprzętu, równoległego obciążenia i zrzutów UNVERIFIED. W p48 DIAG t=520 s max=19209,55 ms. Sonda zdjęta ze źródeł i kopii weryfikacyjnej. SHA256 czystego Game.Gameplay.dll i przywróconej kopii zgodne. Stare lokalne buildy dirty z sondą służyły wyłącznie testom. Nie pakować ich do wydania.

Budżety GIS 77/77. EditMode Win64 253 zaliczone, 124 pominięte, 0 błędów. Test regresji WorldEdgeSetbackOverrideTests.cs sprawdza oba sąsiednie kafle. Pozostałe zmiany w STATUS.md i niniejszym raporcie. Bez zmian ProjectSettings, Packages, asmdef, HANDOVER.md i wspólnych danych. Zastane 15 nieśledzonych .meta pozostawiono.

## Dla lidera

Włączyć do publikacji DW669 fragmenty 4_5 i 5_5 z codex-plac-magazynu-s25/final_s25/world wraz z instancjami, Low i High oraz spójnym manifestem. W próbie były prywatnym nakładanym zestawem, 4 oczekiwane różnice SHA w imporcie, reszta z dotychczasowej wersji. Przeimportować DW678-04 z poprawką obu kluczy. Sprawdzić zatrzymania obrazu na dedykowanym stanowisku i przejazd nowego gracza. Bez publikacji, push ani scalania do main.

Dowody w C:\Users\matma\Documents\Claude\kamion\artifacts\codex-wyplata-player-s25. Logi i PNG w p42–p51, stats.py i stats.txt, final-probe.diff, plany jazdy, logi importu, clean-build.txt, edit-fixed.txt, XML oraz budget-final.txt.
