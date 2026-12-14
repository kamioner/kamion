# 15. Budżet klatki

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/TileScheduler.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Podziel upload, normalne i cooking na kolejkę z limitem czasu. Rejestruj każdą fazę.

## Odbiór

Ślad pracy z kosztami poza coroutine. Zmierz przekroczenia 3 ms WORKING_VALUE i anulowanie.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-15/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
