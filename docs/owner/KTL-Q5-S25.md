# KTL etap 3 — kolejność po odmowie odbioru 21.12

01–07 już przydzielone. Lider integruje zależności przed odbiorem. Etap 3 pozostaje wyłączony w buildzie gracza.

## codex-ktl-q5-08-s25 — Przycięcia publikacji

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

WorldStreamer → fabryka KtlRoot. Dokończ iterator Q5-04. Rozłóż joby siatek, cooking i aktywację na porcje. Mierz łączny koszt publikacji na wątku głównym wszystkich kafli w klatce. Test z kontrolowanym zegarem, anulowaniem, nawrotem i unload ma wykluczyć wyciek, częściowe Ready i wjazd przed kolizją. W przejeździe DW678 → 092-087 wymagaj maksimum 4 ms/klatkę (WORKING_VALUE), zera klatek publikacji >100 ms, 6 Ready i 5 zwolnień. Raportuj też czas do Ready i postoje, żeby wykryć przeniesienie pauzy przed granicę.

## codex-ktl-q5-09-s25 — Uskok pod kołami

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Eksport Q5-07 → KtlRoot → kolizja kół. Sprawdź wspólny profil terenu i drogi z rzeczywistym col_terrain przy dw678-11 / 092-092 (760888,580863) oraz knyszyn-w / 090-108. Offline przetnij trójkąty obu powierzchni, także na osiach i krawędziach jezdni. Powtórz w playerze po 1024 pary raycastów co 2 m, ±5 cm oraz w punktach przecięcia dróg. Zero chybień, max |Δh| ≤ 2 cm na obu stykach, bez utraty kontaktu przy przejeździe w obie strony. Wynik Q5-07 dla samego NMT nie zamyka karty.

## codex-ktl-q5-10-s25 — Urwane tekstury na szwie

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

KtlRoot.Terrain → materiał przy dw678-11 / 092-092 i knyszyn-w / 090-108. Przenieś próbki sceny na brzeg, uzgodnij skalę i fazę UV w świecie, wygaszaj udział koloru i detalu sceny w głąb KTL. Testuj wagi, ciągłość UV i zgodność próbek na brzegu po zmianie LOD i ponownym wczytaniu. W kadrach obu seam i zbliżeniach brak prostej linii zmiany barwy, uciętych bruzd i rozmytego pasa. Zachowaj rzeczywiste granice działek.

## codex-ktl-q5-11-s25 — Niewidoczna tafla

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Sekcja 3 → KtlRoot → powierzchnia wody 121-090 (56,35% powierzchni w danych). Wykorzystaj dekoder Q5-05. Trianguluj z otworami, uzgodnij poziom z NMT i wyklucz zasłanianie przez teren. Testuj sumę powierzchni względem przyciętych pierścieni z tolerancją z kwantyzacji, wyspy i wspólną krawędź. W obu światłach czytelny akwen bez migotania, zalanych wysp i zielonych łat. Udział powierzchni gruntu nie określa udziału pikseli.

## codex-ktl-q5-12-s25 — Brzegi akwenu

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Maska wody Q5-11 → pas brzegowy terenu 121-090. Dopasuj profil i materiał do linii wody, także wokół otworów i na cięciu kafla. Test przekrojów przez wklęsły brzeg, wyspę i granicę ma wykluczyć szczeliny, odwrócone trójkąty i podwójną linię. Z kamery odbioru i dodatkowo z poziomu brzegu grunt dochodzi do tafli bez pionowej ściany, jasnej obwódki i przenikania roślin wodą.

## codex-ktl-q5-13-s25 — Jednolita powierzchnia pól

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Sekcja 3 → maski działek w KtlRoot.Terrain na 109-078, 082-085, 087-063 i 080-080 (83–93% pól). Zachowaj pierścienie i otwory, wiąż kierunek bruzd i przygaszone warianty uprawa/ściernisko/łąka z danymi i trwałym ID. Oznacz warianty zastępcze, raportuj brak granic w źródle. Test porównuje maski z wielokątami i wybór po ponownym załadowaniu oraz cięciu. W każdej próbie widoczny podział zgodny z danymi bez szachownicy i powtarzalnego wzoru.

## codex-ktl-q5-14-s25 — Brak miedz

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Granice działek Q5-13 → warstwa miedz w materiale terenu. Wyznacz wspólne odcinki jeden raz, dopasuj do NMT, wytnij drogi i wodę. Test sąsiednich pierścieni i przecięcia bbox wyklucza duplikaty oraz sztuczną miedzę na cięciu kafla. Na czterech kadrach pól jak w Q5-13 i dodatkowo z drogi miedze rozdzielają faktyczne działki, bez prostokątnej siatki i jednakowych obwódek.

## codex-ktl-q5-15-s25 — Las widoczny jako punkty

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Sekcja 3 i punkty → instancje drzew KtlRoot na 095-140, 096-142, 101-139. Użyj prototypów i LOD kafli-scen, osadź pnie na NMT. Wyprowadź gęstość z danych, podaj źródło i zestaw liczby instancji na ha przed i po wykluczeniach. Testuj deterministyczne rozmieszczenie, brak dubli, drzew na jezdni i wodzie oraz zachowanie instancji przy LOD. Z góry czytelne korony zamiast punktów, w ruchu bez nagłego zaniku lasu.

## codex-ktl-q5-16-s25 — Powtarzalne bryły wsi

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Sekcja zabudowy → KtlRoot → własna biblioteka wariantów wiejskich z generatora Blendera. Rozróżnij domy, stodoły i zabudowania gospodarcze według typu, rzutu i dachu. Zapisz licencje i wersję biblioteki. Testuj dobór po ID, skalę, okap, osadzenie i ponowne ładowanie. Na próbach wiejskich z audytu 109-078, 082-085, 087-063, 080-080 pokaż użyte typy i warianty. Z drogi brak serii identycznych fasad, lewitacji i przenikania dachów.

## codex-ktl-q5-17-s25 — Przekrój drogi gminnej

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

GRF1 → KtlSurfaces → jezdnia i collider. Rozwiń profile Q5-06 na potwierdzonym odcinku gminnym z audytu, podaj ID i źródło klasy, szerokości, spadku i nawierzchni. Testuj przekroje na łuku, łączeniach i wszystkich 20 pozycjach granicznych trasy jako regresję. Profil renderu i kolizji zgodny z danymi, bez klinów gruntu i przerw pod kołami. Sprawdź detail-3 oraz 761620,578815. Nie przypisuj klasy gminnej bez danych.

## codex-ktl-q5-18-s25 — Poszarpane pobocza

Bez Unity i build_world. Napisz testy EditMode/PlayMode dla tej ścieżki. Render, pomiary playera i wykonanie testów Unity należą do Q5-19.

Krawędzie profilu Q5-17 → pobocze → NMT. Połącz materiał i spadek pobocza z terenem na odcinku gminnym, sprawdź regresję 092-091 / 092-090 przy 760602,20 i 576767. Testuj obie strony łuku i styk odcinków pod kątem szczelin, nakładania i odwróconych trójkątów. W detail-3 i przy zjeździe kołem z asfaltu ciągłe pobocze bez zębów, uskoku i utraty podparcia.

## codex-ktl-q5-19-s25 — Ponowny odbiór etapu 3 w Unity

Unity wymagane wyłącznie w tej karcie. Sprawdź PHONE_RUN. Przed Unity zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-ktl-q5-19-s25. W finally wykonaj pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner codex-ktl-q5-19-s25. Jeden proces na katalog, wszystko na pierwszym planie.

Przed zajęciem slotu sprawdź na swoim HEAD integrację fabryki, pasów NMT, KtlReview, poprawek Q5-04–07 i wszystkich Q5-08–18 wraz z biblioteką oraz zgodnym manifestem. Kolejka działa równolegle. Przy brakach zgłoś liderowi BLOKADA z listą i poleceniem wznowienia po integracji. Nie scalaj. Przeczytaj kryteria z task.md 08–18. Uruchom zbiorczo EditMode/PlayMode i TileLab.LabBuild.Review z obiema scenami High według WYNIKI.md odbioru 21.12. Probe.exe w widocznym oknie, osobno zdjęcia, -drive i -drive -seams. Powtórz trasę 12 288 m od dw678-11 do 092-087 z parametrami bazowymi. Zachowaj CSV klatek, koszt publikacji, Ready, postoje, GC, pamięć, p50/p95/p99/max i liczbę >100 ms (baza 6, max 991,53 ms). Porównaj raycasty obu scen i granic trasy. Dodatkowo przejedź ciężarówką w obu kierunkach z telemetrią kół. Sprawdź zgodność kamer, obejrzyj 24 PNG photos i 24 seams przed i po, odrzuć czarne lub brakujące zdjęcia. Dołącz porównania i werdykt dla każdej karty. TAK tylko po spełnieniu wszystkich kryteriów, bez regresji budżetów i błędów playera. Inaczej NIE z ID, kadrem i pomiarem. Nie aktywuj w buildzie gracza.

## Wspólne wymagania każdej karty

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06, ADR 0546, 0968 i 1070. Pracuj tylko na własnej gałęzi i w swoim worktree. Bez push, merge, zmian ProjectSettings, Packages, asmdef, archiwum i wspólnych danych. Generatory i jawne authored_overrides. WIP i STATUS.md po każdym kroku, raport i dowody w artifacts/<nazwa>/WYNIKI.md. Sprawdź wcześniejsze prace Q5-04–07 i zależności wskazane w karcie. Jeśli bazy brakuje, przygotuj i sprawdź łatkę integracyjną na lokalnej kopii odpowiednich źródeł. Wskaż liderowi brakujące zależności. Nie uznawaj niepodłączonej zmiany za odebraną.

D107 offline. Skompiluj zmieniony C# przez Roslyn/.NET na kopii, uruchom test ścieżki od danych KTL do wyniku w grze na rzeczywistej próbce i przypadku brzegowym. Generator i pytest wyłącznie przez cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py (dla generatora zastąp argumenty po wgpy.cmd). Podaj pomiary przed i po, założenia oznacz WORKING_VALUE, brak pomiaru UNVERIFIED.

Wzorzec C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-odbior-unity-s25\retest\final\. Visual QA przed i po w Q5-19 na tych samych kamerach photos/cameras.txt i seams z KtlReview, bez zmian pozycji, FOV i celu, Win64 D3D11 High 1280×720 clear i overcast. Kadry dodatkowe zachowaj osobno.
