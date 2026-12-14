# 9. Siatka terenu

Jedyny plik do zmiany to `game/Assets/_Project/World/Runtime/Procedural/TerrainJobs.cs`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Generuj normalne, UV i indeksy w Burst wraz z dopasowaniem różnych rozdzielczości.

## Odbiór

Brak T-junction i pęknięć, pomiar najdłuższej publikacji MeshData.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-9/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
