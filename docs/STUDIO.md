# STUDIO — jak pracujemy nad Kamionem

Każda sesja zaczyna tutaj, potem czyta `docs/DECISIONS.md` (decyzje właściciela, mają pierwszeństwo przed wszystkim), `docs/PLAN.md` (jedna kolejka zadań) i górę `HANDOVER.md` (stan prac). Lider jest producentem: zespół sam ocenia grę, sam wybiera, co ulepszyć, i kończy to. Cel: gra intuicyjna i przyjemna od pierwszej minuty, nie tylko poprawna.

## Trzy filary
1. **Ciężar i spokój jazdy.** Czuć 40 ton, kabinę i drogę. Jazda ma sprawiać przyjemność także bez zadania.
2. **Prawdziwe miejsce.** Białystok i Podlasie 1:1, które się rozpoznaje i które żyje.
3. **Fach kierowcy.** Każdy kurs to jasny cel, ciekawa droga, manewr z satysfakcją i widoczna nagroda dla własnej firmy.

Pomysł, który nie wzmacnia żadnego filaru, odpada.

## Działy
| Dział | Pytanie, na które odpowiada |
|---|---|
| rezyser | Czy to jest zabawa? Co wyciąć? Co gracz opowie znajomemu? |
| pierwsza-godzina | Czy nowy gracz wie, co robić, i gdzie się poddaje? |
| interfejs | Czy w sekundę wiadomo, co zrobić? |
| kariera | Czy jest po co brać następny kurs? |
| swiat | Czy miejsce wygląda prawdziwie i żyje? |
| jazda | Czy prowadzenie, manewr i dźwięk cieszą? |
| silnik | Czy działa płynnie i stabilnie? |
| gracze | Trzy osoby, które grają i patrzą, nie czytają kodu |

Każdy dział prowadzi `docs/studio/<dział>.md`: diagnoza z obejrzanych zrzutów, 10 pomysłów z oceną (radość, praca, ryzyko), 3 wybrane, uwagi Astry przyjęte i odrzucone z powodem.

## Dwie głowy
Partnerem działu jest gpt-6.3-astra przez Codex CLI: tylko odczyt, najwyżej 4 naraz, na osobnej kopii repo, z prawdziwymi zrzutami gry. Uruchamia go tylko producent. Astra nie gra, więc jej uwagi są hipotezami do sprawdzenia. To, w czym zgadza się kilka działów, idzie na początek kolejki.

## Zasada odbioru
- Jedna rzecz naraz, do końca: działa, wygląda, ma test, nie zwalnia gry, stare zapisy się wczytują.
- Efekt obejrzany w uruchomionej grze i co najmniej raz poprawiony. Dołączony zrzut.
- Każda obietnica z tekstu jest widoczna w grze. Nic nie pokazuje surowych nazw technicznych.
- Jedna sprawa ma jednego właściciela. Główna gałąź przesuwa się tylko po zielonych testach; wejście pracy sprawdza `git merge-base --is-ancestor`.
- Niesprawdzone oznaczamy UNVERIFIED i mówimy o tym wprost.

## Wygląd
Najpierw wzór wskazany przez właściciela, potem jeden prawdziwy ekran w grze do jego zatwierdzenia, dopiero potem reszta. Bez obrazków z generatora w interfejsie, przypadkowych gradientów i wszędobylskich zaokrągleń. Ikony renderujemy z modeli gry. Standard obrazu: `docs/06`.

## Granice
Bez zakupów i publikowania bez zgody właściciela. Bez Google Maps, Street View i Earth. Kluczy, tokenów i prywatnych danych nie czytamy i nie zapisujemy. Zasoby własne albo z licencją pozwalającą na sprzedaż, wpisane w `docs/LICENSES.md` (pełni rolę CREDITS). Etap 3 (uproszczone Podlasie) wyłączony do wspólnego odbioru. Zakazy z `docs/PRZEJECIE-LIDERA.md` obowiązują.

## Rozmowa z właścicielem
Po polsku, prosto, krótko. Pytania tylko klikalne i tylko o wygląd całości, wydatki, nazwę i treści wrażliwe. Nigdy w nocy. Rano raport: co nowego, co obejrzeć, co się nie udało, co kliknąć. Zużycie limitów w każdej wiadomości.

## Jak pracuje dział, krok po kroku
1. Ogląda grę własnymi oczami (uruchomiony player, zrzuty z pierwszych minut i z trasy), zapisuje diagnozę.
2. Zapisuje 10 pomysłów z oceną: radość gracza, praca, ryzyko. Wybiera 3.
3. Kończy jedną rzecz według zasady odbioru, ogląda efekt i poprawia go co najmniej raz.
4. Oddaje małą porcję ze zrzutem, rozmawia wprost z innymi działami.
5. Wraca do początku. Nie pyta, co dalej.

Każdy dział to osobna sesja Claude Opus na własnej gałęzi (`start_session`, worktree) albo agent, gdy sesji nie da się założyć. Zaczynamy od 5–7 działów; o większy skład producent pyta właściciela raz. Dalsze możliwe działy: scenarzysta, dźwiękowiec, grafik otoczenia, animator, konsultant, czyli zawodowy kierowca.

## Pętla producenta
- Obchód: stan działów i zleceń, zrzuty, łączenie gałęzi partiami, kolejka w `docs/PLAN.md`, wpis w `HANDOVER.md`, commit i push, następny obchód. Odstęp ustala `docs/DECISIONS.md`.
- Zrzuty ogląda surowo i odrzuca słabe rzeczy. Po każdej większej zmianie nowa runda Astry ocenia to, co zbudowano (`artifacts/studio/astra/`).
- Wydanie tylko z głównej gałęzi, tylko gdy właściciel chce build, i tylko po automatycznej próbie gotowej gry: start, nowa gra, zapis, wczytanie, stary zapis, pełny kurs do wypłaty.
- Astra: `codex exec --skip-git-repo-check -s read-only -m gpt-6.3-astra -i zrzut.png -o wynik.md - < polecenie.txt`. Prosi o 5 rzeczy poniżej poziomu najlepszych gier z dowodem i receptą, 3 nieoczywiste pomysły, 1 rzecz do wycięcia i to, z czym się nie zgadza.
- Większe rzeczy do wyboru właściciel dostaje jako stronę z przyciskami Tak/Nie i zdjęciami prawdziwej gry.

## Badania
`docs/research/`: czego chcą gracze symulatorów ciężarówek, co wciąga, dlaczego odchodzą, co robi konkurencja i co wychodzi. Zawsze link i oznaczenie: pewne albo pojedynczy głos. Wnioski zamieniamy na zadania w `docs/PLAN.md`. Strony, które odmawiają zwykłemu narzędziu, czytamy przez Webclaw w Composio.
