# TOP-15 gry · fala 6

Gałąź codex-game-triage6-s25, baza 556f1c590, commit kart aa729cdc3. Źródłem jest sekcja Backlog w docs/owner/BACKLOG-S21.md. Porównałem numerowane przydziały w WYNIKI.md z codex-game-triage-s25 i fal 2–5. Wykluczyłem 75 ID, decyzje właściciela i zlecenia tile-*. B-030 i B-042 dotyczą konkretnych wcześniejszych wpisów o zatoce i wiatach, bez budowania kafli.

Karty 0 → 15, w tym 6 S i 9 M (WORKING_VALUE). S do pół dnia, M około sesji. Priorytet mają informacje dla kierowcy, kabina i widok trasy. Po wyczerpaniu bezpośrednich poprawek uwzględniłem także generatory, walidację i pomiar. W sześciu kartach warunkowych objaw wymaga potwierdzenia. B-234 dostarcza przekrój i ewentualną propozycję do integracji. B-101 ostrzega o fladze bez rozstrzygania godzin zakazu.

| Nr | ID | Karta | Skala | Zakres |
|---:|---|---|:---:|---|
| 1 | B-101 | [Ostrzeżenie GPS o ograniczeniu godzinowym](zadania/warunek-hgv.md) | M | UI |
| 2 | B-066 | [Ślady dłoni na kierownicy w widoku kierowcy](zadania/chwyt-kierownicy.md) | M | Kabina |
| 3 | B-135 | [Spójne wskazanie limitu po minięciu granicy zabudowy](zadania/lipowa.md) | S | Warunkowe |
| 4 | B-214 | [Właściwe ustawienia po zmianie paczki gry](zadania/profil-startowy.md) | S | Warunkowe |
| 5 | B-030 | [Płynny wjazd i wyjazd z zatoki Andersa](zadania/koncowki-zatoki.md) | M | Droga |
| 6 | B-042 | [Właściwa wiata przy przystanku z rozpoznanym typem](zadania/typ-wiaty.md) | M | Świat |
| 7 | B-028 | [Młode drzewa i odstęp od jezdni](zadania/rzedy-drzew.md) | M | Warunkowe |
| 8 | B-060 | [Ciągła sylwetka lasu podczas zmiany LOD](zadania/okap-krywlany.md) | M | Warunkowe |
| 9 | B-234 | [Drzewa za drogą serwisową przy DK8](zadania/serwisowka.md) | S | Warunkowe |
| 10 | B-211 | [Trasa GPS przez właściwą łącznicę podczas drugiej wizyty](zadania/jeroniki.md) | M | Walidacja |
| 11 | B-106 | [Płynna zmiana kamery przy pracującym silniku](zadania/plynnosc-kabiny.md) | M | Warunkowe |
| 12 | B-247 | [Droga drugiego hamowania w tym samym przejeździe](zadania/drugie-hamowanie.md) | S | Pomiar |
| 13 | B-196 | [Właściwe podłoże po przesunięciu granicy regionu](zadania/zasieg-orto.md) | S | Generator |
| 14 | B-206 | [Aktualne obiekty przy drodze po zmianie parsera](zadania/warstwy-osm.md) | S | Generator |
| 15 | B-138 | [Wykrywanie pustych pasów terenu na styku zdjęć](zadania/maski-orto.md) | M | Walidacja |

## Kontrola i przekazanie

Sprawdziłem nagłówki kart względem backlogu i pięciu tabel. Powtórzeń ID 0. Z 36 ścieżek zapisu 25 istnieje, 11 jest nowych. W 105 parach brak wspólnych plików projektu. Każdy wykonawca prowadzi STATUS.md na własnej gałęzi i osobny katalog dowodów. [Bramki GIS](budzety.txt) zaliczone 77/77 w 114,77 s przez wgpy.cmd na niezmienionej grze.

Zmienione pliki to STATUS.md, WYNIKI.md, budzety.txt i powyższe karty. Bez implementacji, uruchamiania wykonawców, Unity, build_world i nowych PNG. Wyniki w grze UNVERIFIED.

Liderze, sprawdź `git diff --stat 556f1c590 codex-game-triage6-s25`, przypnij wspólną bazę i przydziel karty według wolnych miejsc. Przed przydziałem B-030 i B-042 porównaj rezerwacje overrides.yaml z bieżącymi pracami terenowymi. Po integracji B-206 powtórz B-135 na świeżym ekstrakcie, a po B-196 porównaj zasięg mozaiki z maskami B-138.
