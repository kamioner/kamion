# g21-podpory-s25 · B-536 · LandingLegContact

Fala 21 · L (WORKING_VALUE). Cel gracza — Przejechać z naczepą przez wypukły wjazd na plac.
Zależności — B-077 i tor F. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Vehicle/Physics/CombinationModel.cs`. Poza listą zapisu tylko odczyt. Wygeneruj rampę w teście. Policz kontakt w punkcie podpory przez istniejący model sił zestawu. Zachowaj niezależność kontaktów kół.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/LandingLegContact.cs`
- `game/Assets/_Project/Vehicle/Physics/LandingLegContact.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave21LandingLegContactTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave21LandingLegContactTests.cs.meta`
- `game/Assets/_Project/Vehicle/Physics/CombinationModel.cs`

## Odbiór
Unity. Na tej samej rampie zmień prześwit złożonych podpór. Reakcja w punkcie styku występuje tylko dla niskiego wariantu. Po zjeździe zanika bez przyrostu energii na postoju.
Zapisz prześwit, reakcję, moment i energię przed wjazdem, na szczycie i po zjeździe. Powtórz postój oraz próbę regresji B-077.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-podpory-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-podpory-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-536 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-podpory-s25/WYNIKI.md. Bez push i scalania.
