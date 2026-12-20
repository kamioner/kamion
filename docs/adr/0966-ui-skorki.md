# ADR 0966 · Skórki PC (D105)

Propozycja 14.12.2026, do ADR 0283. Model prezentacji dostarcza dane i akcje. Widok wiąże kontrolki po nazwie i typie. Katalog Resources/Skins/<id> dostarcza manifest, tokeny, USS, opcjonalne UXML oraz ikony. Unity importuje USS przed buildem. Rejestr odkrywa manifesty bez listy w kodzie. Brakujący szablon dziedziczy po Dyspozytorni. Wybór należy do lokalnych preferencji użytkownika.

Nowe panele korzystają z UI Toolkit. Zachowujemy Canvas w HUD i ustawieniach ze względu na budżet GC, istniejące sterowanie padem, safe area i testy. Adapter pobiera te same tokeny. Wyszukiwanie kontrolek odbywa się poza pętlą jazdy. Walidator odróżnia ekrany oczekujące na migrację od błędów aktywnych widoków.

Koszt to dwa mechanizmy prezentacji na czas migracji i zależność od importu zasobów Unity. Instalacja UXML po wydaniu gracza poza zakresem.
