# 8. Czytnik

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/KtlReader.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Waliduj zakresy, CRC, wersje i hash biblioteki przed alokacją.

## Odbiór

Złoty wektor zgodny z Pythonem. Odrzuć urwany blok i nieznaną wersję krytyczną.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-8/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
