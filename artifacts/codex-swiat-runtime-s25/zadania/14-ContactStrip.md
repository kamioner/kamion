# 14. Kontakt kół

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/ContactStrip.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Twórz pas kolizji jezdni i pobocza, aktywuj bryły przy obiektach, zostaw daleki teren bez colliderów.

## Odbiór

Przejazd przez szew w obie strony bez utraty kontaktu, hash niezależny od workerów.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-14/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
