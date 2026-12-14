# Kamion · interfejs PC i dotyk

**Rekomendacja do wyboru właściciela — Puls.** Ma najwyższy minimalny kontrast tekstów interfejsu spośród czterech palet. Zachowuje bursztyn, matową powierzchnię i dolne instrumenty ADR 0283. Wzrok przechodzi od dużych cyfr do wskazówki skrętu po prawej. Minusem jest rozbudowany dół w trybie rozszerzonym. Na trasie domyślnie zostaje minimalny. Jeśli priorytetem jest planowanie kursów, drugi wybór to Dolina z dużym polem trasy. Wybór pozostaje otwarty.

[Inwentarz](UI-INWENTARZ.md) · [HUD PC](HUD-MENU-PC-0283.md) · [decyzje](../11_DECYZJE_WLASCICIELA.md) · [ruch](RUCH-AI.md) · [schemat pętli](../adr/0288-petla-s8-dw671-tykocin.md)

## Język projektu

|Kierunek|Zasada i typografia|Siatka przy 1080p|Ograniczenie|
|---|---|---|---|
|Puls|Wyświetlacz pokładowy. Krótki ukośny znacznik, SemiBold 64, prędkość 56.|Główne pole i boczny kontekst 1,55 do 1. Odstęp 24, narożnik 8.|Rozdziel podpowiedzi i kontrolki przy dużej skali.|
|Kwit|Dokument przewozowy. Kapitaliki nagłówka 54, cyfry tabelaryczne, perforacja i pieczęć.|Ramka 24, podsumowanie przed tabelą, odstęp 32, narożnik 0.|Jasna powierzchnia wymaga próby nocą. GPS przeniesiony w lewo dla spójności z podsumowaniem.|
|Dolina|Zakola Narwi, pasy zadrzewień i schemat odwiedzanych miejsc. Nagłówek Regular 64.|Mapa na pełnej szerokości z listą w polu mapy, odstęp 28, narożnik 28.|Izolinie wyłączone w GPS, w ruchu tylko najbliższy węzeł.|
|Zmiana|Tablica dyspozytora. Kontrastowy nagłówek 64, pozioma kolejka frachtów i osobny wiersz szczegółów.|Pięć pól ofert, odstęp 16, narożnik 0.|Koral ma dużą powierzchnię w menu. W czasie jazdy zarezerwować go dla wyboru i komunikatu.|

Kwit, Dolina i Zmiana celowo zmieniają akcent ADR 0283, żeby sprawdzić odpowiednio czytanie dokumentów, orientację w terenie i szybki wybór zadania. Kolory sygnałów pojazdu są niezależne od motywu. Zielone światła mijania, czerwona obwódka ograniczenia. Zachować priorytety i znaczenia ISO 2575 z projektu. Rysunki są koncepcją, zgodność ikon wymaga odbioru w grze.

Inter Regular i SemiBold we wszystkich stylach. Zweryfikowany [tekst SIL OFL 1.1](../../game/Assets/_Project/UI/Resources/Fonts/Inter-OFL.txt) towarzyszy obu plikom OTF. Zachować licencję i zastrzeżoną nazwę. [16 własnych symboli](../../tools/ui/mockups/icons.svg) na siatce 24, kreska 2, zaokrąglone końce. Ten sam słownik w czterech motywach. Obrys dziedziczy kolor. Sygnet, zestaw, diagram skrętu i mapa są autorską geometrią w views.js. Mapa służy wyłącznie prezentacji, bez skali i bez podkładu GIS.

## Tokeny i pomiar

Źródło dla każdego stylu to `tools/ui/mockups/<id>/tokens.json`. Kolory w sRGB. Tabela zawiera pomiar kontrastu na powierzchni panelu, ostatnia kolumna dotyczy przycisku. Pełny wynik w kontrasty.csv.

|id|tło / panel|tekst / pomocniczy|akcent / napis|tekst|pomocniczy|akcent|przycisk|
|---|---|---|---|---:|---:|---:|---:|
|puls|11191C / 1C292D|F5F5EF / B7C7CA|FFBC59 / 172126|13,66|8,57|8,96|9,82|
|kwit|E9E4D6 / FFFBEE|202F48 / 475572|244D99 / FFFFFF|12,99|7,22|7,81|8,09|
|dolina|DCE9DF / F6FAEE|143D33 / 395C53|08644E / FFFFFF|11,36|7,01|6,74|7,14|
|zmiana|201A30 / 302943|FFF8EF / D6CBDD|FF9778 / 25192D|13,08|8,82|6,53|7,92|

check.mjs linearyzuje kanały sRGB, waży luminancję współczynnikami 0,2126 / 0,7152 / 0,0722 i porównuje (Lmax + 0,05) / (Lmin + 0,05) z 4,5. Badanie obejmuje wskazane pary tekstowe i znak na bieli. Linie rule są pomocnicze. Nie używać ich jako jedynego wyróżnika stanu. Pomiar nie obejmuje antyaliasingu mapy ani pełnego audytu dostępności.

## Kontrakt wdrożenia

Wartości projektowe **WORKING_VALUE** obejmują wymiary, dane scenariusza, czasy, ceny, nazwy firm, wykres i odległości z makiet. Koszty wdrożenia na arkuszu są oceną jakościową UNVERIFIED. Dane ekonomii pochodzą docelowo z konfiguracji i księgi.

1. Zaimportować wybrany płaski JSON przez generator edytorowy do serializowalnej klasy z polami string i int. Kolory bg, surface, ink, muted, accent, onAccent i rule parsować przez ColorUtility.TryParseHtmlString. Wygenerować stałe uGUI oraz zmienne USS np. `--kamion-surface` pod :root dla nowych ekranów. Wspólne geometrie ikon przełożyć na siatki lub atlas generowany przy imporcie. Nie dodawać parsera SVG do pętli jazdy.
2. Zachować uGUI dla DrivingHud, kabiny, lusterek i dotyku. BootMenu i PcSettingsPanel przerobić w miejscu. Nowe listy firmy można wdrażać w UI Toolkit po próbie fokusu w jednym panelu. Jednocześnie aktywny jeden właściciel wejścia. Teksty przez HudTexts, PcSettingsTexts i katalog napisów firmy. Bez sklejania tłumaczeń w prefabach.
3. Baza 1920 × 1080, margines 80, moduł 4, 12 kolumn pomocniczych, tekst 24, etykieta 19, wiersz min. 64, akcja główna 76. W Unity w jednostkach ADR 0283 mnożyć przez 4/3. Przy 1440p wynik 2560 × 1440. Dla 21:9 i 32:9 środek 16:9, reszta to świat. Na 2560 × 1080 odsunięcie 320 z każdej strony, na 3840 × 1080 po 960. Przy powiększeniu przewijać listę i zawijać opis, nie ścinać cyfr.
4. Na telefonie 2400 × 1080 liczyć od safe area. Lewy kciuk obsługuje koło i wybór biegu, prawy pedały. GPS oddzielony od hamulca, komunikat nad drogą. Trzymać osobne identyfikatory dotyku do puszczenia. Sprawdzić ergonomię na urządzeniu. Makiety PNG są statyczne.

## Komponenty i stany

|Element|Reguła zachowania|
|---|---|
|Przycisk i zakładka|Akcja pełna, zaznaczenie odwrócone z pogrubieniem. Fokus 4 px z przerwą 6 px. Po naciśnięciu odwróć wypełnienie. Niedostępny element podaje powód.|
|Lista, tabela, karta|Nazwa wyrównana w lewo, PLN do prawej z przecinkiem. Zaznaczenie aktualizuje jedną kartę, sortowanie zachowuje ID. Brak ofert prowadzi do zmiany filtru.|
|Wykres i postęp|Wpływy z siedmiu dni, wyróżniony ostatni dzień. Po fokusie data i kwota. Pasek zawsze z opisem liczbowym. Nieznana wartość ma napis „Brak danych”.|
|Mapa i GPS|Linia ciągła do celu, przerywana na powrót. Gdy ETA traci ważność, ukryj czas. Oddziel cel od wizyty w tej samej miejscowości. D98 utrzymuje ostrzeżenie mostowe.|
|Dialog|Na postoju fokus trafia na anulowanie. Po potwierdzeniu blokuj duplikaty do odpowiedzi. Esc przywraca wywołujący element.|
|Toast i błąd|Jedna krótka wiadomość drogowa bez przejmowania wejścia. Błąd zapisu zostaje do potwierdzenia z opcją ponowienia. Streaming działa bez komunikatu, dopóki droga jest dostępna.|
|Suwak i przełącznik|Strzałki zmieniają wartość, Enter zatwierdza. Podawaj liczbę i jednostkę oraz stan słowny obok przełącznika.|
|HUD|Na PC I przełącza szczegóły. Bez żywych zegarów zostają prędkość, bieg i pneumatyka. W kabinie z zegarami tylko sygnały zgodnie z HudVisibility. Alarmy zastępują podpowiedź nad paskiem. W manewrze pomoc rampy zajmuje miejsce ładunku.|

D102 wymaga jednego przedsiębiorstwa na profil. Przyjęcie rezerwuje zlecenie. Wypłata zwiększa licznik tylko raz. Trzecia opłacona dostawa odblokowuje oferty. Kwit pokazuje 860 zł wpływu i 108 zł zużytego paliwa, wynik 752 zł. Paliwo opłacone wcześniej, saldo rośnie z 18 460 do 19 320 zł. Cena jest stała z pliku. Zamykać dzień o północy symulacji. D103 ogranicza pierwsze próby kolejki do scen testowych.

Rezerwy P2 wpinać w rejestr modułów pulpitu. Kadra i garaże należą do firmy, salon i tuning do zestawu, umiejętności i osiągnięcia do profilu, sesja sieciowa do startu, województwa do wyboru regionu. Pokazywać po udostępnieniu funkcji.

## Odtwarzanie w PowerShell

Z katalogu głównego worktree, Node i Edge. Pakiet lokalny pod ignorowanym artifacts. Renderer przechwytuje adresy lokalnie i korzysta z plików repo.

```powershell
npm.cmd install --prefix artifacts/ui-s25-cache --ignore-scripts --no-audit --no-fund playwright-core@1.55.0
$out = '../../../artifacts/codex-ui-projekt-s25'
New-Item -ItemType Directory -Force $out
node tools/ui/mockups/render.mjs $out > "$out/kontrasty.csv"
node tools/ui/mockups/check.mjs
```

Dla innego położenia Edge ustawić $env:EDGE. Przy innym położeniu worktree zmienić $out. Parametr po znaku zapytania w index.html wybiera start, baza, oferty, mapa, hud, kwit, ustawienia lub dialog. Telefon tylko puls. Kod wyjścia różny od zera sygnalizuje błąd albo przepełnienie badanych kontenerów PC.

## Podział pracy po wyborze

Ścieżki pod game/Assets/_Project/UI, również planowane. Lider spina kontrakty i przejścia między modułami. Pełne karty w artifacts/codex-ui-projekt-s25/zadania. Po integracji wymagane testy na buildzie High clear i overcast, osobno klawiatura, pad, dotyk, światło nocne, powrót po awarii i powiększenie HUD.

|UI|Zakres|Po UI|Wyłączny zakres plików|
|---|---|---|---|
|01|Motyw i ikony|—|UiFonts.cs, Theme/UiTheme.cs, Theme/UiGlyphs.cs|
|02|Układ i fokus|01|Layout/UiViewport.cs, Layout/UiFocus.cs, Layout/ActionDialog.cs|
|03|Tytuł i region|02|BootMenu.cs, StartMenuOptions.cs, AboutPanel.cs|
|04|Profil i zapis|02|Career/ProfilePicker.cs, Career/SaveBrowser.cs, Career/RecoveryDialog.cs|
|05|Pulpit zmiany|04|Garage/ShiftView.cs, Garage/ModuleRegistry.cs|
|06|Oferty i klienci|05|Garage/MarketView.cs, Garage/ClientView.cs|
|07|Plan wizyt|06|Navigation/FullMapView.cs, Navigation/VisitList.cs|
|08|GPS i komunikaty|02|Navigation/MiniMapView.cs, Navigation/NavHudLayout.cs, Navigation/RoadToast.cs|
|09|Pasek PC|08|Driving/DrivingHud.Desktop.cs, Driving/InstrumentStrip.cs|
|10|Kabina i lustra|09|CabDisplays/ClusterLayout.cs, CabDisplays/DinLayout.cs, Driving/MirrorGlassImage.cs|
|11|Dotyk|08|Driving/TouchWidgets.cs, Driving/PhoneHud.cs|
|12|Opcje i lusterka|02|Settings/PcSettingsPanel.cs, Settings/PcSettingsTexts.cs, Settings/MirrorPreview.cs|
|13|Wejścia|12|ControlSettingsPanel.cs, InputBindingsPanel.cs, Settings/AxisPreview.cs|
|14|Zestaw i stacja|05|Garage/VehicleView.cs, Garage/ManifestView.cs, Garage/PumpView.cs|
|15|Plac i rampa|14|Delivery/YardView.cs, Delivery/DockGuide.cs, Delivery/ActionList.cs|
|16|Kwit i księga|15|Career/ReceiptView.cs, Career/DayReport.cs, Career/LedgerView.cs|
|17|Okna systemowe|02|SystemViews/PauseView.cs, SystemViews/LoadingView.cs, SystemViews/IncidentView.cs|
|18|Narzędzia kierowcy|05|Garage/MailView.cs, Garage/RadioView.cs, Garage/AlbumView.cs, Garage/TrainingView.cs|
