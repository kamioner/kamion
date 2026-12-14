# 18. Integracja streamingu

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Pod flagą wybieraj scenę albo KTL. Zachowaj floating origin i blokadę niegotowego szwu.

## Odbiór

Przejazd scena–KTL–scena, błąd CRC i powrót. Bez flagi przebieg jak w #12.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-18/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
