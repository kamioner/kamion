# Fala 21 · DK65 z Moniek do Grajewa

Wymaga integracji odebranej fali 20 i gotowych Moniek.

```powershell
$w = './artifacts/regen-wave-21-s25'
& "$w/prepare.ps1" -Wave20Accepted -WhatIf
& "$w/chain.ps1" -Pilot -WhatIf
& "$w/chain.ps1" -PilotAccepted -WhatIf
& "$w/reimport.ps1" -Tile dk65-grajewo-08 -WhatIf
& "$w/final.ps1" -WhatIf
& "$w/final.ps1" -VisualAccepted -WhatIf
```

[Wspólna procedura wykonania i odbioru](../regen-wave-20-s25/README.md#wykonanie-fal-2024). Domyślny `chain` i `chain -Pilot` kończą na 09. Obejrzyj PNG i przejedź 01–09 w obu kierunkach przed `chain -PilotAccepted`. Druga faza weryfikuje wejścia pełnej kolejki i przelicza szew 09/10 po udostępnieniu grafów obu stron. Bieżące blokery danych są w [planie etapu 3](../../Data/Plans/d67-etap3/PLAN.md).

Sprawdź szew Mońki/01 na way 98072434, zjazd na DW670, przejazdy kolejowe, przeprawy przez Biebrzę, Kanał Rudzki i w Rudzie oraz wlot DW665. Dodaj linki obu kierunków dla 23 przejść planu.

`prepare` i obie fazy `chain` sprawdzają także NMT kotwicy `monki`. Zatrzymują falę przed importem lub generacją, jeśli metadane kotwicy zawierają braki próbek albo naprawę IDW w jezdni. Po przygotowaniu kompletnej kotwicy sprawdź różnice wysokości na szwie NMT 2022/2025 w bramce szwów.
