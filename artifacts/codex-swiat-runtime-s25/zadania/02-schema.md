# 2. Schemat KTL2

Jedyny plik do zmiany to `tools/worldgen/ktl/schema.py`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Zapisz nagłówek ADR 0546, indeks i sumy kontrolne. Dodaj limity długości.

## Odbiór

Identyczny SHA przy odwróceniu kolejności wejść. Złoty wektor z dwoma blokami.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-2/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
