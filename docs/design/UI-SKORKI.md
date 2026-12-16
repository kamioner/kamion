# Skórki PC · D105

## Audyt wejściowy

W UI 14 plików importuje UnityEngine.UI. BootMenu składa uGUI w Build, pozycjonuje Label w jednostkach projektu, kopiuje UiPalette do static readonly i ma własne tło. StartMenuOptions dostarcza opcje startu. AboutPanel buduje tekst licencji. PcSettingsPanel tworzy wiersze, segmenty i podgląd w kodzie, ma pending, Apply i Cancel. PcSettingsTexts przechowuje treść. UiFonts dostarcza kroje, UiViewport przelicza safe area i skalę.

FullMapView łączy uGUI (Trip, CargoOffers, OfferStatus) z rysowaniem mapy. NavigationService publikuje TripIds i TripLabels, NavStreamFollower asynchronicznie kwalifikuje oferty. RequestTrip ma skutki w grze. Pulpit firmy z inwentarza nie ma samodzielnego odpowiednika w tej gałęzi.

DrivingHud.Desktop buduje DesktopStrip, MainRow i ExtendedRow z ręcznymi wektorami oraz wielkościami tekstu. HudLayout odpowiada za geometrię. HudTexts w Input/Display/HudModel.cs buforuje napisy. Zachować warunkowe przypisania i kolory alarmów. CabDisplays używa DisplayCanvas, DisplayPalette i osobnych layoutów przyrządów. Skórka interfejsu nie powinna przemalowywać fizycznej deski.

Game.Gameplay zależy od Game.UI. Widoki dostają dane i delegaty, bez zależności odwrotnej. EditMode ma referencję do Game.Editor, bez bezpośredniej referencji do Game.UI.

## Jak zrobić nową skórkę

1. Skopiuj UI/Skins/Resources/Skins/list do sąsiedniego katalogu o własnym identyfikatorze. Kopiuj wyłącznie pliki źródłowe. Unity nada kopii nowe GUID. Ustaw id zgodne z katalogiem, title, version 1, fallback dysp i required Base, Offers, Hud, Settings. Zachowaj unikatową nazwę.
2. W tokens.json podaj kolory #RRGGBB, opacity z zakresu (0,1], size, gap i radius w pikselach projektu, font normal lub bold oraz rozmiary speed i gear. Wybierz Kamion → UI → Generate skin variables. Zapisz variables.uss razem ze źródłem. Krój bazowy pochodzi z motywu Unity i UiFonts, font określa odmianę. Sprawdź polskie znaki.
3. Dostosuj style.uss. Zmienne obowiązują na .sheet. Własne ikony jako Sprite w Icons/ pobiera Skin.Icon po nazwie z dziedziczeniem. W USS można odwołać się do własnego zasobu przez url. Dla każdej grafiki dodaj pochodzenie w docs/LICENSES.md.
4. Opcjonalnie skopiuj Base.uxml lub Offers.uxml z dysp. Brak pliku uruchamia dziedziczenie struktury, przy zachowaniu własnych stylów. Każda nazwa z tabeli musi wystąpić dokładnie raz. Zmiana kolejności jest dozwolona. Błędny wariant jest pomijany. Domyślna dysp jest obowiązkową częścią wydania.
5. Uruchom Kamion → UI → Validate skins oraz testy SkinCatalogTests i SkinSwitchTests. Sprawdź Rozgrywka → Skórka, anulowanie, zastosowanie i ponowne wejście. Obejrzyj oba stany giełdy, również wygaśnięcie wybranej oferty. Sprawdź kontrast kontrolek i ostrzeżenia HUD nad sceną w obu pogodach.

|Widok|Kontrakt|Dane i działanie|
|---|---|---|
|Base|Label status, Button offers, Button back|Komunikat nawigacji, przejście do wyboru, powrót na mapę|
|Offers|Label status, ScrollView choices, Button confirm, Button back|Migawka TripIds/TripLabels. Wybór lokalny, RequestTrip dopiero po zatwierdzeniu|
|Hud|DesktopStrip, MainRow/Speed i MainRow/Gear (uGUI Text)|HudReadout porównuje wartości, HudTexts udostępnia gotowe napisy|
|Settings|Panel, wiersz Skórka z Value oraz dwoma przyciskami|SkinChoice podgląda, zatwierdza lub cofa wybór|

Wybór jest lokalny w PlayerPrefs pod ui.skin obok istniejących preferencji UI. Osobne kariery wymagają podpięcia identyfikatora profilu, kiedy powstanie usługa profili. Przywracanie nieznanego id wybiera dysp. Rejestr wczytuje zasoby dołączone w czasie budowania gry.

Pulpit i oferty mają kontrakty UXML. Dwa adaptery Canvas zachowują geometrię w C#. Pozycje z UI-INWENTARZ bez wdrożonego widoku są raportowane jako oczekujące. Docelowy moduł dodaje model, szablon bazowy, kontrakt i testy akcji. Przed przełączeniem hosta sprawdzić fokus, powrót i obsługę pustych danych.

## Kontrakty inwentarza

UI-KONTRAKTY.txt zawiera po jednym wierszu na ekran. Kolumny oddzielone znakiem | oznaczają nazwę z inwentarza, względną ścieżkę szablonu bez rozszerzenia, stan, pola i akcje. Stan pending to propozycja wiązań do weryfikacji w karcie M01–M17. Walidator wymaga zgodności spisu, zgłasza brak wdrożenia i kontroluje nazwy już dostarczonych UXML, również w katalogach kart. Akcje są typu Button. Wdrożenie wymaga jeszcze hosta i modelu. Canvas sprawdzają testy PlayMode z KAMION_SKIN_CAPTURE ustawionym na katalog zrzutów.

## D105 · Plan pracy, odjazdy i prowadzenie

Po otwarciu mapy wybierz Bazę. Station pobiera stan kabiny i zestawu oraz wykonuje trzy ujęcia na czas wizyty z podłączoną naczepą. Dwa mniejsze obrazy są powiązane z tractor i trailer, tło z yard. Kadry bazują na bodyBoxes w definicjach fizyki. Wymiary i parametry kadru to WORKING_VALUE. Pole pickup dotyczy najbliższego dostępnego załadunku według odległości w EPSG:2180 od punktu kwalifikacji. Źródłem uprawnionych ID pozostaje NavStreamFollower.

W Offers wymagany Image map pokazuje bieżącą trasę FullMapView. Wybór w Departure zmienia kartę kursu. Dopiero confirm wywołuje RequestTrip. Zwykła trasa ma kartę trasy, przewóz z katalogu cargo_trips.authored ma dokument zlecenia. Oglądanie dokumentu nie rezerwuje ładunku. Wspólne reguły board.uss są ładowane przed style.uss. Token darkMap wybiera ciemne tło mapy w giełdzie i dziennym GPS. Nocna minimapa zachowuje ciemne tło.

MiniMapView zachowuje Canvas i NavGuidance. Fragment Journey.uxml pokazuje na PC cel, zegar, przyjazd i czas jazdy z kabiny. Etykieta czasu jazdy nie obejmuje pracy na postoju. Fragmenty Journey i Departure dziedziczą po dysp. List korzysta też ze wspólnej struktury Base. Nazwy wymaganych pól w SkinCatalog.Create.

Po zajęciu slotu i sprawdzeniu PHONE_RUN ustaw KAMION_SKIN_CAPTURE na bezwzględny katalog PNG i uruchom pwsh scripts/test.ps1 -Platform PlayMode -Filter 'Skin;NavHudTests'. DrivingLab używa punktów kontrolnych GPS z NavHudTests i nazw z nav_trips.json. Test sprawdza zaznaczenie i brak wysłania żądania. Dla visual-qa ustaw KAMION_QA_SKIN na dysp albo list oraz przekaż -Pc -Tier High -Cameras chase-hud. DrivingLab bez konfiguracji testowej nie instaluje GPS.
