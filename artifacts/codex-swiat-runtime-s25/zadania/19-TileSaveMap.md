# 19. Zgodność zapisów

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/TileSaveMap.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Mapuj wersję grafu, ID i kilometraż na pozycję. Obsłuż brak segmentu.

## Odbiór

Wczytaj zapis po aktualizacji i po rollbacku bez teleportacji na przeciwny pas.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-19/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
