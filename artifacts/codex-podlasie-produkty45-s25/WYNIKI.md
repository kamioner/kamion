# Podlasie R3, runda 45, 20.12.2026

Trzy scalone kafle z exit=0. Wszystkie trzy ścieżki fizyczne usunięte, gałęzie usunięte po ponownej kontroli scalenia. W magazynie 3 690 041 441 B, 1002 pliki w manifestach. Sprawdzono rozmiary, SHA-256, 393 nagłówki glTF 2 z długościami (390 fragmentów świata) i 3 trasy KRTG. Ponownie odczytano manifesty przez istniejące junctiony na F.

| Kafel | Bajty produktów | Zmiana wolnego miejsca w GB | SHA-256 |
|---|---:|---:|---|
| 062-099 E | 1471736731 | UNVERIFIED | OK |
| 063-107 D | 1011399822 | +7,299 | OK |
| 067-106 C | 1206904888 | +11,899 | OK |

GB dziesiętne. Pomiary w removed.log obejmują równoległe operacje, nie mierzą rozmiaru samego checkoutu. D i C skopiowano do revisions na F wraz z prywatnymi produktami, dowody QA zabezpieczono też w centralnych artifacts kafli. Na E zweryfikowano istniejącą kopię rundy 44. Po rmwt pozostał katalog bez rejestracji Git. Automatyczna kontrola odrzuciła próbę bezpośredniego usunięcia. Runda 44 dokończyła usuwanie katalogu i aliasu. Runda 45 potwierdziła ich brak i usunęła gałąź. Brak odrębnego pomiaru dla E. Pominięto globalne prune przy końcowej kontroli, bo próba wskazała cudzy wpis g114-b9001.

Usunięto 16 prywatnych Library (12 C, 3 D, 1 E wskazany przez lidera, sprzętowo HDD). W audycie brak kwalifikujących się Temp. Pominięto równoległe rmwt i utraconą rejestrację g123-b9915. Lista własnych operacji w cache.log.

| Dysk | Wolne przed w B | Wolne po w B |
|---|---:|---:|
| C | 120274194432 | 120406573056 |
| D | 52860956672 | 101055733760 |
| E | 6297038848 | 50027020288 |

Dowody w tym katalogu obejmują JSON dla każdej gałęzi, free.csv, removed.log, cache.log i tests.log. Cztery wskazane zestawy GIS przez wgpy.cmd, 77 zaliczonych. Bez Unity, visual-qa i modyfikacji świata. Bez push i scalenia.

Zmiany obejmują STATUS.md, docs/produkty-podlasie-s25.md oraz ten katalog. Lider może wykonać import według sekcji rundy 45 w dokumentacji i odbiór w playerze.
