from cache import d,b,ids,rows,tiles,approved,sys,Path,csv,shutil
a=Path(r'C:\Users\matma\Documents\Claude\kamion\artifacts')
q=a/'lead-s25/queue.txt'
assert sys.argv[1:]==['--append']
audit=list(csv.DictReader((d/'sha.csv').open()))
assert [(r['id'],r['path'],r['sha256']) for r in audit]==[(t,f['local_path'],f['sha256']) for t in ids for f in tiles[t]]
log=(d/'check.log').read_text()
names=[]
table=[]
for t in ids:
 name=f'tile-{t}-r2-s25'
 old=(a/f'tile-{t}-s25/task.md').read_bytes()
 row=rows[t]
 status='w coverage.csv' if t in approved else 'BLOKADA'
 note=f'Obowiązuje nowa ścieżka $cache = \'{b/t}\'. Użyj nazwy {name} dla worktree i raportu.'
 if t not in approved:
  note+=f"\nKomplet plików manifestu. Brak zatwierdzenia w coverage.csv. Sprawdź blocked*.csv i sources.authored.json przed stagingiem. Braki NMT {row['missing_nmt']} węzłów, orto {row['missing_orto']} pikseli. Nie omijaj blokady. Uzgodnij z liderem uzupełnienie pokrycia i PRG."
 body=old+f'\n\n## Lider 18.12 — dane gotowe: cache w {b/t} (prep6)\n{note}\n'.encode()
 dest=a/name/'task.md'
 dest.parent.mkdir(exist_ok=True)
 if not dest.exists():
  with dest.open('xb') as h:h.write(body)
 assert dest.read_bytes()==body
 names.append(name)
 check='0' if t+' exit=0' in log else '—'
 table.append(f"| {t} | {len(tiles[t])} | OK | {status} | {row['missing_nmt']} | {row['missing_orto']} | {check} | {name} |")
before=q.read_bytes()
lines=before.decode('utf-8-sig').splitlines()
add=[n for n in names if n not in lines]
assert all(lines.count(n)<=1 for n in names)
if add:
 with q.open('ab') as h:h.write((('' if not before or before.endswith(b'\n') else '\n')+'\n'.join(add)+'\n').encode())
after=q.read_bytes()
assert after.startswith(before) and all(after.decode('utf-8-sig').splitlines().count(n)==1 for n in names)
print(len(add),len(names),len(approved.intersection(ids)))
(d/'queue-added.txt').write_text('\n'.join(names)+'\n')
report=f"""# Podlasie prep6 • 18.12.2026

Cache w `{b}` odtworzony dla 36/36 kafli. Katalog bazowy powstał od zera. 435 ścieżek, 303 unikalne pliki, 11 224 406 111 B bez powtórzeń. Wspólne pliki są dowiązaniami twardymi NTFS na F. Cache tylko do odczytu przez zadania. Rejestr i indeksy SHA 36/36. Rozmiary i SHA-256 zgodne z manifestami. Pobrania GUGiK po zerwaniach wznowione. XYZ przeliczone na ASC bez interpolacji według prep. OSM Geofabrik © OpenStreetMap contributors, ODbL.

36 nowych task.md w artifacts, stare treści zachowane z sekcją prep6 na końcu. Dopisano {len(add)} pozycji do lead-s25/queue.txt. Sprawdzono poprzednią zawartość i pojedyncze wystąpienie każdej nazwy. Produkty 0 → 0.

**20 kart ma zatwierdzone pokrycie.** Pozostałe 16 jest w Data/Plans/podlasie-s25/blocked*.csv, również z wcześniejszych partii. Pełny cache nie uzupełnia luk danych. Lider powinien rozwiązać blokady przed budową, w tym sprawdzić PRG dla 108-063 oraz PRG/BDOT i granicę dla 120-107. Nie zmieniano manifestów, rejestru ani bramki pokrycia.

Kontrole skryptem prep5 scripts/stage-podlasie.ps1 z -CacheRoot wskazującym katalog kafla. CheckOnly 3/3, kreska oznacza brak uruchomienia. Cztery zestawy budżetowe 77/77. Bez stagingu do Data/raw, build_world, Unity, visual-qa i PNG. Brak zmian wizualnych.

Dowody w tym katalogu obejmują sha.csv, audit.log, cache-path.txt, check.log, tests.log i queue-added.txt. W gałęzi zmieniono STATUS.md oraz pliki prep6 w artifacts (ids.txt, cache.py, cache-path.txt, dispatch.py, WYNIKI.md).

| Kafel | Pliki | SHA | Pokrycie | Brak NMT (węzły) | Brak orto (px) | CheckOnly exit | Zadanie |
|---|---:|---|---|---:|---:|---:|---|
"""
(d/'WYNIKI.md').write_text(report+'\n'.join(table)+'\n',encoding='utf8')
for file in ['WYNIKI.md','queue-added.txt','tests.log','check.log','cache.py','dispatch.py','ids.txt']:
 shutil.copyfile(d/file,a/d.name/file)
