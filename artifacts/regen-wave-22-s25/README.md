# Fala 22 · DW676 z Wygody do Supraśla

Wymaga gotowych kotwic `bialystok-wygoda` i `dk8-wasilkow-01`.

```powershell
$w = './artifacts/regen-wave-22-s25'
& "$w/prepare.ps1" -WhatIf
& "$w/chain.ps1" -WhatIf
& "$w/reimport.ps1" -Tile dw676-suprasl-01 -WhatIf
& "$w/final.ps1" -WhatIf
& "$w/final.ps1" -VisualAccepted -WhatIf
```

[Wspólna procedura wykonania i odbioru](../regen-wave-20-s25/README.md#wykonanie-fal-2024). Dodaj linki obu kierunków dla ośmiu przejść planu. Sprawdź obie jezdnie Wygody, narożniki kafli 01 i 06 oraz dojazd za most na 08. Porównaj geometrię i rzędne także na zachodnim szwie 01 z `dk8-wasilkow-01`, który leży poza osią DW676.
