from pathlib import Path
import re,subprocess,sys
a=Path(__file__).parent
root=Path('game/Assets/_Project')
arc=Path('archive/gameplay-s25')
graph={p:set(d) for p,*d in map(str.split,(a/'graph.txt').read_text().splitlines())}
g={p for p in graph if p.startswith('Gameplay/')}
t={p for p in graph if p.startswith('Tests/')}
src={p:(root/p).read_text(encoding='utf-8-sig') for p in graph}
guids=set()
for ext in ('unity','prefab','asset'):
 for f in Path('game/Assets').rglob('*.'+ext):
  guids.update(re.findall(rb'guid:\s*([0-9a-fA-F-]{32,36})',f.read_bytes()))
keep={}
for p in sorted(g|t):
 m=re.search(rb'guid:\s*([0-9a-fA-F-]{32,36})', (root/(p+'.meta')).read_bytes())
 assert m
 if m[1] in guids:keep[p]='GUID'
 if 'UNITY' in graph[p] and p in g:keep[p]='Unity'
 if p in g and re.search(r'RuntimeInitializeOnLoadMethod|InitializeOnLoad|\[MenuItem',src[p]):keep[p]='callback'
for p in sorted(graph.keys()-t-g):
 for d in graph[p]&g:keep.setdefault(d,p)
def close():
 for p in sorted(keep):
  for d in graph[p]&g:keep.setdefault(d,p)
while True:
 n=len(keep)
 close()
 if n==len(keep):break
dead=g-keep.keys()
tests={p for p in t if graph[p]&dead}
mixed={p for p in tests if (graph[p]&g&keep.keys())-({"Gameplay/CargoFit.cs"} if "FITCALL" not in graph[p] else set()) or p in keep}
runtime=set(keep)
while mixed:
 for p in sorted(mixed):
  for d in graph[p]&g:keep.setdefault(d,p)
 while True:
  n=len(keep)
  close()
  if n==len(keep):break
 dead=g-keep.keys()
 tests={p for p in t if graph[p]&dead}
 mixed={p for p in tests if (graph[p]&g&keep.keys())-({"Gameplay/CargoFit.cs"} if "FITCALL" not in graph[p] else set()) or p in keep}
print(len(runtime),len(keep))
(a/'core.txt').write_text('\n'.join(('gra ' if p in runtime else 'testy ')+p+' <- '+keep[p] for p in sorted(g-dead)))
for group in [g,t,set(graph)]:
 for items in (group,group-dead-tests):
  print(len(items),sum(len(src[p].splitlines()) for p in items))

print("GUID",len(guids),"archiwum",len(dead),len(tests))
if "move" in sys.argv:
 assert not arc.exists()
 batches={}
 for p in sorted(dead|tests):
  batches.setdefault(Path(p).parent,[]).extend([p,p+".meta"])
 for parent,files in batches.items():
  dest=arc/parent
  dest.mkdir(parents=True,exist_ok=True)
  for i in range(0,len(files),140):
   subprocess.run(["git","mv",*[str(root/p) for p in files[i:i+140]],str(dest)],check=True)
 lines=["# Fale gry S25 — K-02","", "Ścieżki względem game/Assets/_Project. Każdy wpis obejmuje plik C# i jego .meta. Przywracaj pary przez git mv razem z zależnościami i testami.", ""]
 for title,items in [("Poza domknięciem gry i testów mieszanych",dead),("Testy wyłącznie archiwizowanych funkcji",tests)]:
  lines.extend([f"## {title} ({len(items)})","",*["- "+p for p in sorted(items)],""])
 (arc/"INDEX.md").write_text("\n".join(lines),encoding="utf-8")
