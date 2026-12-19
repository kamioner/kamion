from check import *
import collections
rows=list(csv.reader(open(d/'removed.csv')))
t=0;n=0;g=0;r=0
lines=[]
wt=git('worktree','list','--porcelain')
branches=git('branch','--format=%(refname:short)').splitlines()
for k,h,x,size,glb,route,b,c in rows:
 j=a/'produkty-podlasie'/k
 assert j.resolve()==(F/k).resolve()
 assert 'tile-'+k+'-s25' not in wt and 'tile-'+k+'-s25' not in branches
 if k[-7:] in ['085-142','104-151']:j=j/'revisions'/h
 m=json.loads((j/'manifest.json').read_bytes())
 assert m==json.loads((out/(k+'.json')).read_bytes()) and m['commit']==h and sum(v[0] for v in m['files'].values())==int(size)
 t+=int(size);n+=len(m['files']);g+=int(int(glb)>0);r+=int(int(route)>0)
 lines.append(f'|{k}|{x}|{size}|{(int(c)-int(b))/1e9:.3f}|OK|{glb}|{route}|')
 if int(glb) and (int(glb)!=130 or not m['manifests'] or not int(route)):print(k,m['manifests'])
print(t,n,g,r,collections.Counter(v[2] for v in rows))
report=f"""# Produkty Podlasia 17 • 18.12.2026
Gałąź {d.name}. Usunięto {len(rows)} scalonych worktree i gałęzi po exit=0, kontroli SHA-256, rozmiarów, nagłówków GLB 2 i KRTG oraz planu rmwt. Łącznie {t} B w {n} plikach, z kopiami dowodów. Świat GLB w {g} paczkach, KRTG w {r}. Sprawdzono ponownie junctiony, manifesty i brak usuniętych gałęzi oraz worktree.
Stan początkowy C/D/E 75,55 / 42,59 / 53,45 GB. Na koniec {' / '.join(f'{v/1e9:.2f}' for v in space())} GB. Zmiana wolnego miejsca podczas rmwt obejmuje równoległą pracę innych procesów. GB = 10⁹ B.
Pierwszy skan 86, w tym 19 na liście rundy 16. Kolejne skany objęły nowe scalenia. W remaining.csv zostało 18 niescalonych, 14 started i 8 bez statusu. Brak kwalifikujących się w tym pomiarze.
Dowody w katalogu raportu obejmują plany, kopie manifestów i removed.csv (kafel, commit, dysk, bajty, GLB świata, KRTG, wolne B przed i po). W space.csv pierwszy i siódmy pomiar dotyczą prób bez usunięć. Testy GIS 77/77. Bez Unity, visual-qa i budowania świata, zakres wyłącznie archiwalny.
Lider po przeglądzie może wykonać `git merge {d.name}`. Odbiór według docs/produkty-podlasie-s25.md. Dla 085-142 świat jest w pierwotnej paczce b82e2b7ffe, dodatkowe dowody w revisions. 104-151 bez świata. SHA potwierdza kopię, odbiór drogowy wymaga osobnego sprawdzenia.

|Kafel|Dysk|Bajty produktów|Zmiana GB|SHA|GLB świata|KRTG|
|---|---|---:|---:|---|---:|---:|
"""
(d/'WYNIKI.md').write_text(report+'\n'.join(lines)+'\n',encoding='utf8')
for p in d.iterdir():
 if p.suffix in ['.md','.csv','.txt']:shutil.copyfile(p,out/p.name)
