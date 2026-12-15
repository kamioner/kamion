# 13. Roślinność i propsy

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/PointRenderer.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Złóż WorldInstanceSet z runów według komórki. Dodaj wspólny HLOD i grupowanie.

## Odbiór

Brak pominiętych drzew. Porównaj liczbę wywołań i p50 z wersją KTL1.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-13/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
