# Fala 30 · przekazanie liderowi

Baza 02f1254dc. Z 46 pozycji S27 odjęto po 10 kart z katalogów zadania fal 28 i 29, także te jeszcze w toku. Pozostało 26, przydzielono 10, odłożono 16. S27 wystarcza na pełną falę, więc nie proponuję S28.

## Kolejność odbioru

Wszystkie karty można uruchomić równolegle w osobnych worktree. Kolejność służy porównaniu wyników. Po próbach na makietach lider sprawdza w playerze przejazd Białystok–Knyszyn–Tykocin–S8–Białystok z zapisem i bez, objazd, cofanie przy doładowaniu i zgodność kwitu. Wyniki playera UNVERIFIED.

| Karta | Podstawa | Co porównać |
|---|---|---|
| [B-845](zadania/b845.md) | B-804 01a2a81ab | Żywe strony po kolejnych powrotach |
| [B-846](zadania/b846.md) | B-815 3189b7565 | Terminy luster i opróżnienie kolejki |
| [B-839](zadania/b839.md) | graf pętli | Świt na szwie i bez zmiany kafla |
| [B-820](zadania/b820.md) | GPS, TownPassage | Wizyty po powrocie na plan |
| [B-842](zadania/b842.md) | B-819 013dce177 i D105 | Cel i ciągłość głosu w obu skórkach |
| [B-828](zadania/b828.md) | B-807 b72c350e6 i D102 | Nowa marża i stary kwit |
| [B-835](zadania/b835.md) | tor F | Siła i droga przy zwalnianiu hamulca |
| [B-836](zadania/b836.md) | tor F | Sterowanie biegiem na zjeździe |
| [B-812](zadania/b812.md) | tor F | Zanik obciążenia i powrót momentu |
| [B-840](zadania/b840.md) | tor F | Czasy kontaktów osi i impulsów |

## Kontrola i rezerwa

Porównano nazwy plików z kartami codex-ui-projekt-s25, codex-ui-skorki-s25, codex-ruch-ai-plan-s25, falą 29 oraz 111 dokumentami Markdown bezpośrednio w katalogach artefaktów pasujących do *ktl*, *kierown* i *wheel*. KTL-18 rezerwuje WorldStreamer.cs, więc B-817 zastąpiła B-842. Po zamianie 36 wpisów, 36 unikalnych ścieżek, zero trafień. Istnieje 16 plików produkcyjnych, pozostałe to 10 nowych testów z meta. Sześć PlayMode i cztery EditMode. STATUS.md osobno na gałęziach. Niejawne rezerwacje UNVERIFIED.

- B-809 i B-830–834 pozostają w planie AI 11–16 na scenach testowych (D103).
- B-810, 811 i 844 wracają po uzgodnieniu sterowania. B-814 i 843 zostają dla UI, przy czym B-843 wymaga B-828.
- B-817 wraca po zwolnieniu pliku przez KTL-18 (D104). B-822 po potwierdzeniu scalenia B-821.
- B-823–825 wymagają decyzji o wymiarach rur, typach naczep i sieci klientów oraz danych RA lub RG.

## Dowody

Cztery zestawy GIS przez wgpy.cmd, 77 passed in 121.21s, kod 0. Komenda w STATUS.md. Po teście zmieniły się wyłącznie dokumenty. Zakres zmian obejmuje zadania/b*.md, WYNIKI.md i STATUS.md. Bez Unity, visual-qa i PNG, bo nie zmieniono gry ani obrazu. Bez zmian magazynów D106, push i scalania.

Lider może przydzielić dziesięć kart z tego katalogu, zaczynając od B-845 i B-846. Do integracji brać końcowy zestaw po zamianie B-817.
