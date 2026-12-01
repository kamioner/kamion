# Wyniki · codex-w19-seams-s25

Audyt offline trzech szwów wykazał **8 → 0 FAIL** przy 33 przecięciach. Testy **72/72**, w tym 65 budżetowych.

- **S8.** Generator wspólnie wybiera profil ograniczony przez sąsiednią jezdnię. Skok krawędzi asfaltu spadł z 0,500 m do 0,000 m we wszystkich trzech przypadkach. Wynik obustronny 6,750 m dla w251431121 L, 4,500 m dla w536211828 P i 4,875 m dla w536432121 P.
- **DW669 / Krywlany.** Przywrócono w251389617 i w271890047. Dwa waye dają trzy przecięcia z odchyłką osi 0,000 m. Graf ma 393 → 396 węzłów i 452 → 455 krawędzi. Model zapór daje 0,07 → 7,59 m i 0,00 → 6,05 m w parach z ADR 0314.
- **Pliki.** `tools/worldgen/roads/seam_taper.py`, cztery pliki Krywlanych (filtr, graf, manifest i cofnięcia zapór), `tests/gis/test_wave19_seams_s25.py`, ADR 0275 i 0314 oraz `STATUS.md`. Gałąź `codex-w19-seams-s25`, kod i graf do `9981db011`.
- **Dowody.** [Przed](seams-before.md), [po](seams-after.md), [pytest](pytest.log), [przekroje S8](s8-przekroje.png), [graf DW669](dw-graf.png), [archiwalne kadry High](vqa-before/).
- **Do odbioru.** Obejrzano zachowane PNG High clear i overcast. Przebudowa świata, import i nowe rendery Unity pozostają do wykonania w worktree fali 19. Zawarte w raporcie polecenia odtwarzają sześć kafli i uruchamiają odbiór fali. [REPORT.md](REPORT.md)
