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
