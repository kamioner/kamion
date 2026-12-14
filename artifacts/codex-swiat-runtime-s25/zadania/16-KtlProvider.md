# 16. Dostawca

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/KtlProvider.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Odczyt asynchroniczny i cache biblioteki z licznikami referencji. Zwalniaj po zakończeniu Jobs.

## Odbiór

Nawrót w trakcie ładowania nie publikuje starego roota. Bilans pamięci po wielokrotnym powrocie.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-16/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
