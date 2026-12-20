import ast,collections,json,re,sys,time
from pathlib import Path
import export_batch as e
out=Path(sys.argv[1])
a=out.parent
tiles=(a/'codex-etap3-plan-s25/etap3-tiles.txt').read_text(encoding='utf-8-sig').split()
def table(name,rows):
    c=collections.Counter()
    for reasons in rows.values():
        for r in reasons:
            k,_,v=r.partition(':')
            c[k]+=1
            if v:c.update(k+':'+x for x in v.split(','))
    print(name,len(rows),c.most_common(15),flush=True)
    (out/(name+'.json')).write_text(json.dumps(rows,indent=1))
    (out/(name+'.csv')).write_text('source,tiles\n'+''.join(f'{k},{n}\n' for k,n in sorted(c.items())))
if __name__=='__main__':
    logs={}
    for d in sorted(a.glob('codex-ktl-eksport-???-s25')):
        for p in d.glob('*.log'):
            for line in p.open(errors='replace',encoding='utf-8'):
                m=re.match(r"^BLOCKED (podlaskie-\d+-\d+) (\[.*?\])",line)
                if m:logs[m[1]]=ast.literal_eval(m[2])
    table('logs',logs)
    import functools
    e.cached_pbf=functools.cache(e.cached_pbf)
    rows={t:e.availability(t) for t in tiles}
    table(sys.argv[2],{t:r['reasons'] for t,r in rows.items() if not r['ready']})
    b=list(zip(*(r['bbox'] for r in rows.values())))
    print(len(rows),min(b[0]),min(b[1]),max(b[2]),max(b[3]))
