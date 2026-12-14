# 1. Biblioteka tekstur

Jedyny plik do zmiany to `tools/worldgen/ktl/library.py`. Kontrakt opisuje ADR 0546. Nie edytuj wspólnych manifestów, scen ani ustawień. Integrację zależności wykonuje lider.

Porównaj hash pikseli, importer, sRGB, normal map i licencję. Nadaj wspólne ID tylko zgodnym wariantom.

## Odbiór

Dla trzech próbek pokaż manifest zgodnych i odrzuconych plików oraz różnicę UnityFS w buildzie A/B.

Dowody i komendy odtworzenia zapisz w artifacts/ktl-1/. Unity po PHONE_RUN i zajęciu slotu heavy, bez zmiany buildu #12.
