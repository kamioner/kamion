# Fala 24 · DW670 Goniądz–Suchowola

Wymaga integracji odebranej fali 21, w tym grafów, tras i GLB Moniek oraz `dk65-grajewo-01`–`07`.

```powershell
$w = './artifacts/regen-wave-24-s25'
& "$w/prepare.ps1" -Wave21Accepted -WhatIf
& "$w/chain.ps1" -WhatIf
& "$w/reimport.ps1" -Tile dk65-grajewo-06 -WhatIf
& "$w/final.ps1" -WhatIf
& "$w/final.ps1" -VisualAccepted -WhatIf
```

[Wspólna procedura wykonania i odbioru](../regen-wave-20-s25/README.md#wykonanie-fal-2024). Dla każdej wizyty z `przejazd.csv` zmierz wlot, punkt pośredni i wylot obu pasów. Zapisz osobne linki dla przejazdów DK65 06 → 07 → 06 i DW670 20 → 21 → 20. W `corridors` podaj `paths` w kolejności wszystkich wizyt, także dla powrotu. Sprawdź dojazd do DW670, przejazd kolejowy i włączenie w DK8. Odbierz NMPT oraz porównaj rzędne szwów według [planu etapu 6](../../Data/Plans/d67-etap6/PLAN.md).
