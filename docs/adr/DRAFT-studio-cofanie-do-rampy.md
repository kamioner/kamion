# DRAFT: pomoc przy cofaniu do rampy

Status: propozycja działu `jazda`, 25.12.2026. Numer nada producent.

## Decyzja
- Miejsce dla naczepy rysujemy na asfalcie jako to samo pole, które sprawdza bramka rozładunku. Kolor zielony nigdy nie obiecuje więcej niż bramka.
- Przewidywany tor liczy się z geometrii bez poślizgu (oś ciągnika, siodło, środkowa oś naczepy), a nie z drugiej kopii fizyki. Przy prędkości manewru wystarcza, kosztuje mało i ma dokładne wzory do testów.
- Tor rysuje się tylko w kamerze cofania, bez sprawdzania głębi, jak linie w prawdziwych kamerach.
- Powrót do startu używa istniejącego ustawiania zestawu (`RecoverTo`), potem przywraca zapamiętane pozycje obu brył. Fizyka bez zmian.
- Wybór otwiera przytrzymanie luzu, bo na padzie nie ma wolnego przycisku, a luzu nikt nie trzyma. Nic się nie dzieje bez potwierdzenia w panelu.
- Placowy nie zmienia zapłaty, bo gra nie ma premii za manewr.

## Odrzucone
- Osobny klawisz „od nowa”: działałby tylko na klawiaturze.
- Automatyczne cofanie sterowane przez grę: gracz ogląda, zamiast się uczyć.
- Odwrócenie obrazu kamery: zmienia coś, co właściciel ocenił na 5/5 (D84).

## Skutki
Jeden nowy shader i materiał, jedno pole i jedna linia do narysowania na placu. Koszt i wygląd w Unity: UNVERIFIED. Szczegóły: `docs/studio/jazda.md`.
