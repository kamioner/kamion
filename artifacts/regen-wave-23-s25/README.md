# Fala 23 · DK8 od Katrynki do Korycina

Wymaga gotowej kotwicy `dk8-korycin-01`.

```powershell
$w = './artifacts/regen-wave-23-s25'
& "$w/prepare.ps1" -WhatIf
& "$w/chain.ps1" -Pilot -WhatIf
& "$w/chain.ps1" -PilotAccepted -WhatIf
& "$w/reimport.ps1" -Tile dk8-korycin-02 -WhatIf
& "$w/final.ps1" -WhatIf
& "$w/final.ps1" -VisualAccepted -WhatIf
```

[Wspólna procedura wykonania i odbioru](../regen-wave-20-s25/README.md#wykonanie-fal-2024). Domyślny `chain` i `chain -Pilot` wykonują 02–03. Obejrzyj PNG i sprawdź przejazdy przed `chain -PilotAccepted`. Dodaj linki obu kierunków dla 17 szwów. Sprawdź ukośny wyjazd z 01 (way 808947563), przeprawy przez Brzozówkę, koło Popiołówki i nad Kumiałką, wloty DW671 i ograniczenia z `hgv.csv`. Łącznik DW671 do Jasionówki ma osobny etap.
