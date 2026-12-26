# Dział: interfejs
Stan: 26.12.2026, gałąź `studio-interfejs` (zawiera scaloną `studio-pierwsza-godzina`). Podstawa: cztery zrzuty z `docs/studio/zrzuty/`, kod i wizja z `docs/studio/rezyser.md`. Gry nie uruchamiano, wszystko w sekcji „Co obejrzeć” jest UNVERIFIED.

## Diagnoza: czy w sekundę wiadomo, co zrobić?
| Ekran | Odpowiedź | Dowód |
|---|---|---|
| Menu startowe | Nie. Zaznaczony „Plac testowy”, obok „Etap 2”, „1/13”, limit klatek i numer wersji. Tło zasłonięte panelem. | `menu.jpg` |
| Giełda zleceń | Nie. Praca jest piątym, uciętym wierszem. „ETAP2-POWROT”, „Dw678 06”, „Klient: brak danych”. Kwota jest najmniejszym tekstem. Mapa pokazuje okolicę, nie trasę. | `card.jpg` |
| Jazda | Częściowo. Droga i lusterka czytelne, ale nie wiadomo, jak ruszyć. Cel w pasku ucięty przed najważniejszym słowem. „Klakson” zajmuje miejsce. | `hud.jpg` |
| Rampa | Częściowo. Wiadomo, że cofać, ale tekst „godz. 12 · 8 m” trzeba rozszyfrować. Potwierdzenie działało tylko myszą. | `kurs.jpg` |
| Wypłata | Nie. Mały pasek i „Zamknij”, bez następnego kroku. | `kurs.jpg` |
| Ustawienia | Nieocenione, brak zrzutu. | |

## Czego uczy Euro Truck Simulator 2
Obejrzane publiczne zrzuty producenta. Niczego nie pobrano do repo ani nie skopiowano.
- [Ekran tytułowy 1.51](https://blog.scssoft.com/2024/07/151-update-new-title-screen.html): ciężarówka jest bohaterem kadru, a menu to krótka kolumna po lewej: kontynuacja kariery, profile, dodatki, opcje, wyjście. Jedna pozycja jest podświetlona. Profil gracza stoi osobno po prawej. Wersja jest małym tekstem w rogu. Opis podkreśla obsługę padem i kierownicą.
- [Zmiany interfejsu 1.58](https://blog.scssoft.com/2026/01/158-update-ui-ux-changes.html): samouczek zmieniono w podpowiedzi zależne od sytuacji, a pauzę w jeden ekran ze stanem i klawiszami. Klawisze mają kolor akcentu, więc widać je bez czytania.
- Układu listy zleceń w ETS2 nie obejrzano, bo nie znaleziono publicznego zrzutu z pewnego źródła.

Co bierzemy: kolejność (najpierw kontynuacja), jedno podświetlenie, ciężarówka na pierwszym planie, mało pozycji. Co robimy inaczej: prawdziwe miejsce zamiast czarnego studia, firma i saldo nad przyciskiem, bez banerów reklamowych.

## 10 pomysłów
Radość: więcej znaczy lepiej. Praca i ryzyko: więcej znaczy gorzej.
| # | Pomysł | Radość | Praca | Ryzyko |
|---|---|---|---|---|
| **1** | **Menu z jednym zaznaczonym następnym krokiem** | 4 | 3 | 2 |
| **2** | **Karta kursu: co, skąd, dokąd, ile, mapa całej trasy A–B, „Jadę”** | 5 | 3 | 2 |
| **3** | **Cały kurs bez myszy: jeden klawisz potwierdza to, co teraz ważne** | 4 | 2 | 2 |
| 4 | Czytelny kwit z następnym kursem na jednym ekranie (z działem kariera) | 5 | 3 | 2 |
| 5 | Szkic placu zamiast „godz. 12 · 8 m” na ostatnich 100 m | 5 | 4 | 3 |
| 6 | Tło menu z miejsca ostatniego postoju gracza | 4 | 3 | 2 |
| 7 | Pauza z klawiszami i stanem kursu zamiast wyjścia prosto do menu | 3 | 3 | 2 |
| 8 | Przycisk „Klakson” znika na PC | 2 | 1 | 1 |
| 9 | Dwie cechy kursu na karcie: „ciasny prawoskręt · cofanie od lewej” | 4 | 2 | 2 |
| 10 | Większy tekst jednym przełącznikiem dla menu, HUD i kart | 3 | 3 | 2 |

Wybrane i zrobione w kodzie: 1, 2, 3. Następne: 4 i 8.

## Co zrobiono
**Menu główne** (`UI/Skins/Modules/MainMenu`, dane `Gameplay/MainMenuSession.cs`):
- Nowy gracz: zaznaczony „Pierwszy kurs”, pod nim ładunek i cel. Uruchamia mechanizm działu pierwsza-godzina, nie drugi. Enter w menu, Enter na „Jadę”.
- Powracający: zaznaczone „Kontynuuj” z ładunkiem, celem i miejscem, wyżej nazwa firmy i saldo.
- Niżej: Nowa gra, Jazda swobodna, Zmień firmę (gdy jest więcej niż jedna), Ustawienia, Informacje, Wyjście. „Informacje” zostają, bo pokazują wymagane licencje i numer wersji.
- Nowa gra zakłada nową firmę i niczego nie kasuje. Do starej wraca się przez „Zmień firmę”, także gdy ma otwarty kurs.
- Jazda swobodna jest zablokowana przy otwartym kursie, bo gra po wczytaniu każdego regionu wraca do tego kursu.
- Zapis z miejsca, którego nie ma w buildzie, i uszkodzony zapis dają komunikat zamiast błędu.
- Obie skórki. „List przewozowy” używa tego samego układu z własnymi kolorami.

**Menu twórców**: stary ekran z regionami, placem testowym, światłem, jakością i limitem klatek. Klawisz **F9** w menu albo argument `-creator_menu 1`. Argumenty `-scene`, `-shot`, `-tier`, `-fps`, `-ui_settings_tab`, `-first_course` działają jak wcześniej.

**Karta zlecenia**: ładunek jako tytuł, duża kwota, skąd, dokąd, dystans i czas, mapa całej trasy z A i B, „Jadę”. Pierwsza praca jest od razu zaznaczona i przewinięta w całości. „Mońki”, „S8” i „Wasilków” widać tylko wtedy, gdy nie ma pracy; cel GPS nadal zmienia się na mapie. Pasek w jeździe pokazuje sam cel.

**Bez myszy**: Enter albo przycisk kamery na padzie (domyślnie Y) potwierdza rozładunek, a po wypłacie otwiera następne zlecenia. Kamera nie zmienia się tylko wtedy, gdy jest co potwierdzić. Przycisku A nie użyto, bo jest hamulcem postojowym. Enter w czasie jazdy otwiera mapę, a bez kursu listę zleceń.

**Dane**:
- `Nav/place_names.authored.json`: nazwy 153 kafli i puste pola na nazwy 5 klientów. **Dział kariera** wpisuje je w `clients[].name`; pusta nazwa ukrywa wiersz.
- `Nav/course_previews.json`: długość, czas i linia trasy z planera gry. Po zmianie kursów: `KAMION_WRITE_PREVIEWS=1 dotnet test tools/nav-runner/Tests --filter CoursePreview`. Test nie przepuści nieaktualnego pliku.
- Kurs startowy pozostaje w `first_course.authored.json` (`courseId`).

Czas na karcie to szacunek GPS z ograniczeń prędkości: 10,1 km pokazuje ok. 10 min. Na zrzutach ten kurs trwał ok. 18 min, więc liczba jest zbyt optymistyczna. Do zmierzenia w grze.

## Co obejrzeć w grze (UNVERIFIED)
Pusty profil: `KAMION_DATA_DIR` na pusty folder. Zrzut menu: `Kamion.exe -shot menu.png -shot_t 5 -quit_t 8`.
1. **Menu nowego gracza i powracającego**, 1280×720, 1920×1080, 21:9 i 4K: tekst się mieści, zestaw widać w całości, świeci jedna pozycja. To jest zrzut do zatwierdzenia przez właściciela.
2. Mysz, strzałki i pad przesuwają to samo podświetlenie. Esc i B wracają. Klik w puste miejsce nie gubi zaznaczenia.
3. Ustawienia i Informacje otwierają się nad menu, a po zamknięciu zaznaczenie wraca na ten sam przycisk.
4. „Pierwszy kurs”: dwa razy Enter i gracz siedzi w kabinie z przyjętym kursem.
5. „Nowa gra”: wpisanie nazwy klawiaturą, Enter w polu, a na padzie samo „Rozpocznij”.
6. „Kontynuuj” z otwartym kursem, po wypłacie i ze starym zapisem sprzed firm.
7. Karta: linia trasy, litery A i B, długie nazwy, obie skórki.
8. Rampa: Enter i Y potwierdzają, postojowy zostaje zaciągnięty, kamera się nie zmienia. Po wypłacie ten sam klawisz otwiera zlecenia.
9. F9 i `-creator_menu 1` pokazują stare menu. Esc wraca.

## Uwagi Astry
Źródło: `artifacts/studio/astra/interfejs.md`. Astra widziała tylko obrazy i część kodu.
| Uwaga | Decyzja | Powód |
|---|---|---|
| Menu nie wskazuje pierwszego kroku | przyjęta, zrobione | Zgadza się ze zrzutem i kodem. |
| Wybór miejsca z miniaturą w menu | odrzucona | Przywraca wybór regionu na pierwszy ekran. Miejsca są w „Jeździe swobodnej”. |
| Giełda jak narzędzie diagnostyczne | przyjęta, zrobione | Dodany test, który nie przepuszcza identyfikatorów. |
| Mapa ma pokazać całą trasę z A i B | przyjęta, zrobione | Bez podpisów miejscowości przy linii, nazwy są w polach skąd i dokąd. |
| Podpowiedź przy postojowym | przyjęta | Zrobił ją dział pierwsza-godzina. |
| Finał ma rangę powiadomienia | przyjęta | Dodany następny krok. Pełny ekran robi dział kariera. |
| Nawigacja ostatnich 100 m | przyjęta na później | Pomysł 5, wymaga szkicu placu. |
| Zlecenie opisuje wyzwanie kierowcy | przyjęta na później | Pomysł 9, cechy trzeba sprawdzić na trasie. |
| GPS uczy Podlasia | przekazana | Dział swiat musi potwierdzić punkty. |
| Wyciąć „Klakson” na PC | przyjęta na później | Pomysł 8, poza tą porcją. |
| Próba z pięcioma osobami | przyjęta | Jest w planie reżysera, wymaga zgody właściciela. |

## Znane braki
- Pad nie ma klawisza do otwarcia mapy w jeździe swobodnej. Lista zleceń otwiera się padem po wypłacie i w pierwszym kursie.
- Kurs z listy da się przyjąć tylko w promieniu 28 m od punktu odbioru, więc po wypłacie lista może być pusta (dział kariera).
- „Zakład”, „magazyn” i „skład” to opisy, nie nazwy firm.

## Fala 5 — pauza i cechy kursu, 26.12.2026

Gałąź `studio-f-interfejs`. Pomysły 7 i 9 są gotowe do sprawdzenia w grze.

### Pauza

- W jeździe Esc, Start lub prawy przycisk myszy otwiera pauzę. Działa też przycisk „Pauza” w rozwiniętym panelu. Mapa i wybór przy rampie zachowują pierwszeństwo przy Esc i Start.
- Ten sam szablon, tło i skórki co w menu głównym. Zaznaczone „Wróć do jazdy”. W trakcie pauzy stoją symulacja, dźwięk, GPS, automatyczny zapis, podpowiedzi i obsługa rampy.
- Nad przyciskami widać ładunek, cel i dystans GPS. Gdy GPS nie prowadzi po trasie zlecenia, widać odległość do celu w linii prostej. Lokalna data i godzina pochodzą z pliku zapisu po sprawdzeniu identyfikatora dostawy. W jeździe swobodnej nadal nie ma zapisu pozycji zestawu.
- „Klawisze” pokazują obok siebie bieżące przypisania klawiatury i pada. Po zmianie w ustawieniach otwarcie tabeli odczytuje je ponownie. „Ustawienia” otwierają ten sam panel PC co w menu głównym.
- „Wyjdź do menu” wymusza zapis trwającej dostawy. Nieudany albo pominięty zapis zatrzymuje gracza w pauzie i daje możliwość ponowienia. Format zapisu bez zmian. Dane ekranu powstają przy jego otwarciu, a tabela dopiero po wybraniu „Klawisze”.

### Co mówi karta

Dwie cechy w wierszu „Droga” pochodzą z manewrów planera GPS przed uproszczeniem linii mapy. Test `CoursePreviewTests` sprawdza każdą dopuszczoną trasę i osobno przelicza obie oferty stałe. Po zmianie geometrii nierozpoznany układ zjazdów wymaga ponownego sprawdzenia. KTL i przejęcie zestawu pozostają wyłączone.

| Kurs | Co potwierdził planer |
|---|---|
| Palety z Bacieczek | W pierwszych 600 m skręty w lewo o 82° i 91°, potem drugi zjazd z ronda |
| Materiały z Białegostoku | Dwa ronda, na obu pierwszy zjazd |
| Palety zwrotne do Białegostoku | Dwa ronda, na obu trzeci zjazd |
| Palety do zakładu przy DW678, także stałe | Siedem rond, na ostatnim pierwszy zjazd |
| Opakowania do magazynu przy węźle Wiadukt, także stałe | Sześć rond, na pierwszym trzeci zjazd |

### Sprawdzone poza grą

Kompilacja C# z bibliotekami Unity 6000.3.28f1, w tym zestawy PlayMode i EditMode, przeszła. W `dotnet test` przeszło 541 testów, w tym 63 HUD, 98 pętli kursu, 35 sterowania, 3 ustawień, 29 pierwszego kursu, 35 rampy i 278 nawigacji. Jedyny błąd pełnego przebiegu nawigacji dotyczy `RuntimeKeysMatchManifestAndWavSignatures`. W tym drzewie nagrania WAV są wskaźnikami LFS. Sprawdzono składnię XML szablonu, nazwy elementów, unikalność GUID i zgodność danych map z poprzednią wersją.

### Co obejrzeć w grze — UNVERIFIED

1. Obie skórki przy 1280×720, 1920×1080 i 3840×2160. Cała tabela klawiszy, najdłuższe nazwy, czytelność dwóch cech i przycisku „Jadę” na kartach, także stałych.
2. W ruchu i na rampie otworzyć pauzę każdym urządzeniem. Sprawdzić zatrzymanie pojazdu, ruchu i dźwięku. Po wznowieniu A nie zmienia postojowego, B nie wrzuca luzu, Enter nie otwiera mapy. Sprawdzić też Esc na mapie i w wyborze przy rampie.
3. Zmienić przypisanie hamulca postojowego, wrócić z ustawień, otworzyć „Klawisze”. Sprawdzić nowe przyciski i powrót zaznaczenia po zamknięciu tabeli oraz zmianie skórki.
4. Porównać dystans z GPS, potem wskazać inny punkt mapy. Sprawdzić czas zapisu przed i po automatycznym zapisie. Wyjść w trakcie kursu, wybrać „Kontynuuj”, porównać położenie zestawu i stan zlecenia. Powtórzyć na starym zapisie.
5. Uruchomić testy PlayMode w `MainMenuScreenTests`, `StartMenuFlowTests` i `NavTripTests`, w tym blokadę zapisu i ponowienie. W profilerze sprawdzić brak nowych alokacji podczas jazdy. Unity, odczyt prawdziwych nagrań i zrzuty pozostają do odbioru przez producenta.

## Fala 7 — kabina, GPS i wypłata, 26.12.2026

Gałąź `studio-g-interfejs`, baza `19fefcff60`. Wnioski z drugiej oceny Astry w `interfejs.md` i `gracz.md`.

- **Kabina.** Prędkość do 99 km/h ma cyfry powiększone ze 196 do 264 jednostek, bieg z 70 do 120. Znak obok prędkości korzysta z limitu ciężarówki na bieżącym odcinku GPS. Znika przy braku danych lub utracie trasy. Gdy wyświetlana prędkość przekroczy limit, znak ma czerwone tło i jasne cyfry.
- **Pasek manewrowy.** W ustawieniach rozgrywki „HUD w kabinie” ma nadal trzy tryby. „Auto” przy działających zegarach pokazuje mały pasek na postoju, przy cofaniu, przy zaciągniętym postojowym i przez 2 s po zmianie położenia wybieraka. Przy zwalnianiu wraca przy 9 km/h, znika powyżej 12 km/h. „Tylko ostrzeżenia” go wyłącza, „pasek” zostawia pełne odczyty. Bez zmiany formatu ustawień i zapisów.
- **GPS.** Minimapę i ekran konsoli prowadzi ten sam stan. Przy 50 km/h na rondzie przygotowanie zaczyna się ok. 287 m przed wjazdem, manewr ok. 80 m przed nim. Dla zwykłego skrętu jest to ok. 205 i 53 m. Progi i czas paska to wartości do sprawdzenia. Hamowanie nie cofa komunikatu do zapowiedzi. Pasy pokazują się tylko przy dostępnych danych dla wjazdu. Na rondzie zostaje duży numer zjazdu, dystans dotyczy już wyjazdu. Wskazówki lokalne i dyspozytor zachowują pierwszeństwo.
- **Wypłata.** Największa kwota to zapłata z premią pomniejszona o zaksięgowane paliwo. Obok są obie składowe, niżej saldo firmy, ładunek i cofanie przed ofertą. Gdy pomagał placowy, w wierszu cofania jest „Naczepę ustawił placowy”. Bez wpisu paliwa widnieje „Zapłata za kurs”. Po wznowieniu gry koszt ma dopisek „od wczytania gry”. Księgowanie bez zmian.

### Sprawdzone poza grą

Kompilator C# z bibliotekami Unity 6000.3.28f1 przyjął kod gry, edytora, EditMode i PlayMode. W `dotnet test` przeszło 637 testów (68 HUD, 3 ustawień, 281 nawigacji, 161 pętli kursu, 47 rampy, 41 pierwszego kursu i 36 sterowania). Wliczono test starego zapisu bez paliwa i pomiar alokacji logiki paska. Jedyny błąd pełnego przebiegu to `RuntimeKeysMatchManifestAndWavSignatures`. Plik `GPS_B01_01.wav` jest wskaźnikiem LFS. Powtórny przebieg nawigacji bez tego testu przeszedł 281/281.

### Co obejrzeć w grze — UNVERIFIED

1. Obie skórki w 1280×720, 1920×1080 i 3840×2160. W dzień i noc sprawdzić odczyt zza kierownicy, zmianę znaku przy 50/51 km/h, znikanie na odcinku bez limitu oraz bieg dwucyfrowy i wsteczny.
2. Na postoju włączyć R z postojowym, zwolnić hamulec, zmienić kierunek i ruszyć. Sprawdzić trzy tryby HUD, kamerę zewnętrzną, widok rozszerzony i ostrzeżenia nad paskiem.
3. Na tym samym rondzie porównać wolny i szybki dojazd, zatrzymanie przed wjazdem, numer zjazdu na łuku i kolejny skręt. Obejrzeć podświetlenie zalecanego pasa, układ z nisko opuszczonym lusterkiem, kurs z pamięci i wjazd na plac.
4. Porównać wypłatę po własnym cofaniu i po pomocy placowego. Odczytać zysk w sekundę i porównać z przyrostem salda. Sprawdzić stary zapis, wznowienie w trasie, premię, przyciski następnego kursu i długą nazwę firmy.
5. Uruchomić PlayMode w `CabScreensTests`, `PcHudGc0244Tests`, `NavHudTests` i `Petla06ReceiptTests`. W profilerze sprawdzić GC przy zmianach stanu paska i GPS. Zrzuty, pomiar całej pętli jazdy i rzeczywiste WAV pozostają do odbioru w Unity.
