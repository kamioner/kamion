# Białystok Sienkiewicza — DO POPRAWY

Unity Win64 zakończyło się kodem 1 podczas rozpakowywania pakietów, przed uruchomieniem importera. [ENOSPC](win64.log), pomiar Get-Volume C po próbie dał 0 B wolnego. Brak sceny do odbioru. Nie wykonano VQA High clear/overcast przed i po, par render–zdjęcie ani przejazdu zestawem. Legalność HGV pozostaje UNVERIFIED.

## Wyniki

| Kontrola | Przed wznowieniem | Po scaleniu |
|---|---|---|
| GIS | 79 zaliczonych, 1 błąd BASE_M | [100 zaliczonych, 1 błąd miasta](gis.log), szerszy zestaw |
| Szwy | [2, 52 drogi](seams.md) | [4, 88 dróg](four.md), 0 FAIL, 0 UWAGA, 48 wierszy PRZEJŚCIE |
| Zapory | 1 z 7 par bez rozwiązania | [1 z 7](edges.log), południe |
| Eksport | [1235 punktów, 2469 m](export.log) | dane kafla bez zmian względem 91eba403e, zachowano eksport |

Cztery moduły budżetowe przeszły. Prywatny build_world przerwał się przy braku Admin. Wznowienie przez resume.py uzupełniło far_field i manifest. Zweryfikowano 128 GLB fragmentów i 2 GLB tła (High 57 473, Low 8522 trójkąty). Materiały wygenerowano w prywatnym u/. Nie zmieniano danych kafla.

## Dla lidera i codex-bialystok-integ2-s25

1. Zapewnić miejsce dla Library na C: lub przenieść zadanie do zarejestrowanego worktree z wolnym miejscem. Ponowić z katalogu głównego przez `pwsh artifacts/odbior-bialystok-sienkiewicza-s25/accept.ps1` przy zachowanym stagingu b/.
2. Według ADR 0364 obsłużyć wspólny węzeł 207923556 i 261468665 w WorldEdgeBuilder oraz teście GIS. Odcinki 4,198 i 7,816 m nie pozwalają na lokalne cofnięcie zapór o wymagane 8 m. To ryzyko wykazał audyt offline. Unity nie doszło do tego etapu.
3. Odświeżyć wspólny CSV kandydatów (test_city_membership_and_seams wskazuje Antoniuk–Bema). Zweryfikować i włączyć do route_links.yaml połączenia z Industrial C (24 drogi), Bojarami (28), Piaskami (21) i Antoniukiem (15). Wszystkie cztery są tylko kandydatami UNVERIFIED. Sprawdzić dostępność w katalogu i menu po integracji. Przejechać szwy w obie strony i wykonać VQA z kamer kontrolnych pod heavy.

## Obejrzane referencje do późniejszego porównania

Piłsudskiego — sprawdzić narożną kamienicę, ciągłość pierzei, szerokość wlotu i sygnalizację. Azymut zdjęcia UNVERIFIED.

![Piłsudskiego](../../research/refs-bialystok-sienkiewicza/94073301.jpg)

Drugi kadr pokazuje czerwone słupki przy jezdni i otwarty teren za pasem rozdziału. Sprawdzić położenie tych elementów po imporcie.

![Słupki przy jezdni](../../research/refs-bialystok-sienkiewicza/159824099.jpg)

Oba zdjęcia autorstwa Rakoon, CC0. [Metadane i źródła](../../research/refs-bialystok-sienkiewicza/manifest.csv). [Układ ulic](../../research/refs-bialystok-sienkiewicza/README.md) opisuje wariant 1857,75 m ze skrętem na zachód. Eksport ADR 0364 kończy się na wschodniej jezdni Piłsudskiego. Przy porównaniu dopasować wspólne odcinki po współrzędnych.
