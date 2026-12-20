import sys,json
from pathlib import Path
sys.path[:0]=['artifacts/codex-etap3-plan-s25/deps','tools/worldgen/ktl']
from export_batch import availability
p=Path(__file__).parent
tiles=(p/'tiles.txt').read_text(encoding='utf-8-sig').splitlines()
assert tiles==[f'podlaskie-{x}-{y:03}' for x,a,b,skip in [(122,74,106,[99]),(123,73,105,[99,100]),(124,74,103,[100]),(125,75,82,[])] for y in range(a,b+1) if y not in skip]
for t in tiles:
    r=availability(t)
    print(t,'READY' if r['ready'] else 'BLOCKED',*r['reasons'])
