# WORKING_VALUE
Model bazowy zachowuje pierwotny P po Compatible, bez obsługi korekt. Jest to model porównawczy, nie pomiar gry. Strzałka prowadzi do poprzednika. Limit podpisanych wpisów 3.

| deklaracja | wpisy podpisane poza szkicem | baza | oczekiwane |
|---|---|---|---|
| Pallets | B→A, A→P, szkic D→A | P | B |
| Pallets | B→P, A→P | P | Fork |
| Pallets | A→B, B→A | P | Cycle |
| Pallets | A→X | P | Orphan |
| null | A→P | Unknown | Unknown |
| None | A→P | Incompatible | Incompatible |
