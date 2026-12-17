# B-1915 — model odniesienia (WORKING_VALUE)
W bazie e2bbd0c2d4 brak CrateMidnightReport i BACKLOG-S38. Ręczne obliczenie kontrolne dla Pallets, sekundy [86400,172800), grosze PLN.
Otwarcia w kolejności a=50, A=100, B=-7.
Zdarzenia w kolejności podania

- 172800 A kaucja 999 (poza)
- 172799 A potrącenie 30
- 86400 A kaucja 20
- 86399 a wypłata 999 (poza)
- 86401 A wypłata 150
- 86401 a kaucja 10

Oczekiwane zamknięcia w kolejności Ordinal

- A = 100 + 20 - 150 - 30 = -60
- B = -7
- a = 50 + 10 = 60

null → Unknown, None → Incompatible, oba bez wierszy.
