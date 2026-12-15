# 17. Polityka pamięci

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Uwzględnij scratch, kolizje i bibliotekę bez wielokrotnego liczenia.

## Odbiór

Zasymuluj dwa sąsiednie kafle i brak pamięci bez eksmisji pasa jazdy.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-17/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
