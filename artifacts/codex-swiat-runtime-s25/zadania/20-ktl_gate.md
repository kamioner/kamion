# 20. Bramka migracji

Jedyny plik do zmiany to `tools/pcperf/ktl_gate.py`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Porównaj dwa osobne playery, pełną trasę, kamery, GC, RAM, VRAM, FPS i rozmiar z biblioteką.

## Odbiór

Raport zgodny z pc-budgets, p95 per klasa kafla i lista różnic względem #12. Blokuj wydanie przy regresji.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-20/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
