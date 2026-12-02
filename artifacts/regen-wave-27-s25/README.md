# Fala 27 · DK19 Wasilków – Sokółka

[Plan etapu 9](../../Data/Plans/d67-etap9/PLAN.md) i zestaw `Data/build_regions.d67-etap9.json`. Kotwica to `dk8-wasilkow-03` w `d67-full`, z dojazdem DK8 przez `dk8-wasilkow-02`. Fale 25 i 26 poprzedzają 27 w kolejce właściciela. Geometria DK19 korzysta z istniejących kafli DK8.

Uruchamiać na pierwszym planie, w worktree na gałęzi `regen-wave-27-s25`. Wspólny runtime używa `regional-waves.lock`, slotu `heavy`, blokady telefonu, jednego Unity na katalog i usuwa uboczne zmiany ustawień Unity po jego zamknięciu. Przygotowanie jest offline. Weryfikuje manifesty i SHA, PRG, pakiety, zakazy skrętu, NMT kotwicy i braki rastrów. Dla samego planu używać wyłącznie `-WhatIf`.

```powershell
$w = './artifacts/regen-wave-27-s25'
& "$w/prepare.ps1" -WhatIf
& "$w/chain.ps1" -WhatIf
& "$w/pilot-qa.ps1" -WhatIf
& "$w/chain.ps1" -PilotAccepted -WhatIf
& "$w/reimport.ps1" -Tile dk19-sokolka-02 -WhatIf
& "$w/final.ps1" -WhatIf
& "$w/final.ps1" -VisualAccepted -WhatIf
```

1. `prepare` zapisuje bazę High clear i overcast na kotwicy. `chain` bez przełącznika buduje `01–03` po sprawdzeniu wejść. Przed podaniem `-PilotAccepted` wykonać `pilot-qa`, obejrzeć PNG z sąsiadami, przejechać oba rozdzielone szwy oraz potwierdzić ciągłość pomostu i skrajnię wiaduktu `269075493`. `pilot-qa` używa aktualnego grafu kafli podczas renderu i przywraca poprzedni plik po zakończeniu. Przy zmianach w pilocie ponowić `chain` i `pilot-qa`. Bramka sprawdza aktualność odcisków kafli i PNG.
2. Po `chain -PilotAccepted` zweryfikować punkty linków we wszystkich grafach pasów, przede wszystkim oba portale DK19 przy DK8, zmianę liczby pasów na wiadukcie oraz krótki narożnik `20`. Dopisać sekcje `links` i `corridors` ze [szkicu](../../Data/Plans/d67-etap9/route_links.WORKING_VALUE.yaml) do `Data/Streaming/route_links.yaml` po dopasowaniu osi i potwierdzeniu jazdy. Zachować istniejące linki DK8. Każda wizyta ma własną pozycję w `paths`.
3. `final` sprawdza złożone korytarze, szwy, budżety oraz wykonuje High clear i overcast z izolowanymi kaflami i z sąsiadami. Jeżeli wcześniej nie było sceny nowego kafla, zapis bazy oznaczy ją jako `absent`. Obejrzeć PNG w `artifacts/regen-wave-27-s25/vqa`. Po jeździe odbiorowej i akceptacji obrazu `final -VisualAccepted` publikuje spójny zestaw linków, graf kafli i wpisy katalogu.
