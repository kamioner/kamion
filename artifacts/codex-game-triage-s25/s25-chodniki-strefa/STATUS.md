# B-137 · STATUS

- Próba bazowa na SHA `fc8c85a757771d099a3506e8f98b567c0b68f4c3` z przekazanego worktree. Triage `1fae0ade2` ma tę samą wersję `pavements.py` i `built_up.py`. W HANDOVER wydanie #12 czekało na odbiór. Odrębny SHA po zwolnieniu zamrożenia jest `UNVERIFIED`.
- Skan tylko do odczytu wykazał rozbieżność na rzeczywistym łańcuchu `c:w1426780851:13115765885-13115765892` w Knyszynie. Strefa zaczyna się na `s=112,5 m`, podczas gdy w oknie ±30 m stary generator nie emituje żadnego chodnika. Log zawiera wejściowe identyfikatory i sumy dla trzech regionów.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_pavements_0237.py -k implied` po dopisaniu prób regresji na granicy.
