# Kamion · interfejs PC nad sceną gry

**Do wyboru właściciela.** Puls, Kwit, Dolina i Zmiana zostały odrzucone. Dawne tokeny i karty pozostają materiałem historycznym. [Inwentarz](UI-INWENTARZ.md) · [HUD PC](HUD-MENU-PC-0283.md) · [rejestr źródeł](../../research/ui/README.md) · [generator](../../tools/ui/plansze.py).

## Dyspozytornia

Gracz wybiera godzinę wyjazdu. Podświetlony wiersz ustala jednocześnie trasę i przydział naczepy. Widać stawki pozostałych kursów. W kabinie po lewej zostaje lokalna mapa, po prawej czas do rozładunku. Po dostawie wpisy z dziennika układają się w kolejności przejazdu.

|Decyzja|Uzasadnienie i wzór|
|---|---|
|Stała kolumna czasu, kierunek, ładunek, masa i fracht|[Tablica z Białegostoku](../../research/ui/4.jpg) oddziela odjazd od nazwy kierunku. Wyrównanie kwot ułatwia porównanie.|
|Dwa wiersze odczytu, jednostka przy liczbie, własne kontury zegara, paliwa, palety i dokumentu|[Tachograf](../../research/ui/0.jpg), [przyrządy](../../research/ui/1.jpg) i [etykieta](../../research/ui/7.jpg). Ciemny podkład #122029, tekst #FAFAF4 i bursztyn #FFBE49 rozwijają [ADR 0283](HUD-MENU-PC-0283.md).|
|Mapa pod lusterkiem, grot obok odległości, otwarta oś widzenia|[Uchwyt](../../research/ui/8.jpg), [znak kierunku](../../research/ui/5.jpg), [profil ciężarowy](../../research/ui/README.md). Podczas jazdy wskazania mają pochodzić z nawigacji gry.|

## List przewozowy

Na placu gracz wskazuje ciągnik lub naczepę po numerze. Otwiera mapę i wybiera stawkę w miejscu rozładunku. Na jednym druku widzi tylko wybrany kurs. W trakcie jazdy kolejne punkty zastępują minimapę. Widok ten ułatwia śledzenie planu dostawy, ale utrudnia orientację na skomplikowanym węźle. Po odbiorze gracz sprawdza koszty przed zaksięgowaniem.

|Decyzja|Uzasadnienie i wzór|
|---|---|
|Oznaczenia przy obiektach, jedna pozioma dyspozycja i skróty klawiaturowe|[Numery nad rampami](../../research/ui/6.jpg) i [klawisze terminala](../../research/ui/9.jpg).|
|Papier #F2F1E5, numerowane pola, wpis #074F78, potwierdzenie #A1321B|[CMR](../../research/ui/2.jpg) i [list przewozowy](../../research/ui/3.jpg). Uproszczony druk gry. Perforacja jest interpretacją materiału. Kod z [etykiety](../../research/ui/7.jpg) jest przykładowy i nie służy do skanowania.|
|Przystanki w kolejności przejazdu, bieżąca droga pogrubiona, kierunek nad listą|[Rozkład](../../research/ui/4.jpg) i [polskie drogowskazy](../../research/ui/5.jpg).|

## Wspólne ograniczenia

1920 × 1080. Inter Regular i SemiBold z projektu, tekst 14–18 px, pomocniczy 11–13 px. Większy stopień dla odległości, kwoty wyniku i limitu. Nazwy miejscowości z polskimi znakami jak na [drogowskazach](../../research/ui/5.jpg). Wymiary, kolory, skróty i dane kursu mają status WORKING_VALUE. Zdjęcia sprzętu służą wyłącznie badaniu formy. Tła i miniatury pojazdów pochodzą z Unity.

Mapy wykorzystują lokalne OSM z atrybucją na planszach. Generator liczy poglądową trasę po nieskierowanym grafie dróg, bez restrykcji HGV i skrętów. Pozycja HUD jest demonstracyjna, bez synchronizacji z telemetrią. [Pętla S8](../adr/0288-petla-s8-dw671-tykocin.md) pozostaje kontekstem, dostępność kursów w buildzie UNVERIFIED.

## Zachowanie po wyborze

Na telefonie 2400 × 1080 liczyć od safe area. Lewy kciuk obsługuje koło i wybór biegu, prawy pedały. GPS oddzielony od hamulca, komunikat nad drogą. Trzymać osobne identyfikatory dotyku do puszczenia. Sprawdzić ergonomię na urządzeniu. Makiety PNG są statyczne.

|Element|Reguła zachowania|
|---|---|
|Przycisk i zakładka|Akcja pełna, zaznaczenie odwrócone z pogrubieniem. Fokus 4 px z przerwą 6 px. Po naciśnięciu odwróć wypełnienie. Niedostępny element podaje powód.|
|Lista, tabela, karta|Nazwa wyrównana w lewo, PLN do prawej z przecinkiem. Zaznaczenie aktualizuje jedną kartę, sortowanie zachowuje ID. Brak ofert prowadzi do zmiany filtru.|
|Mapa i GPS|Linia ciągła do celu, przerywana na powrót. Gdy ETA traci ważność, ukryj czas. Oddziel cel od wizyty w tej samej miejscowości. D98 utrzymuje ostrzeżenie mostowe.|
|Dialog|Na postoju fokus trafia na anulowanie. Po potwierdzeniu blokuj duplikaty do odpowiedzi. Esc przywraca wywołujący element.|
|Toast i błąd|Jedna krótka wiadomość drogowa bez przejmowania wejścia. Błąd zapisu zostaje do potwierdzenia z opcją ponowienia. Streaming działa bez komunikatu, dopóki droga jest dostępna.|
|Suwak i przełącznik|Strzałki zmieniają wartość, Enter zatwierdza. Podawaj liczbę i jednostkę oraz stan słowny obok przełącznika.|
|HUD|Na PC I przełącza szczegóły. Bez żywych zegarów zostają prędkość, bieg i pneumatyka. W kabinie z zegarami tylko sygnały zgodnie z HudVisibility. Alarmy zastępują podpowiedź nad paskiem. W manewrze pomoc rampy zajmuje miejsce ładunku.|

## Odtwarzanie

W katalogu worktree uruchom poniższe polecenie. KAMION_CAPTURES opcjonalnie wskazuje katalog z oryginalnymi odbiorami. Pliki wynikowe trafiają do artifacts/codex-ui-projekt2-s25. Plansze są statyczne. Karty wdrożenia powstaną po wyborze kierunku.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/ui/plansze.py
```
