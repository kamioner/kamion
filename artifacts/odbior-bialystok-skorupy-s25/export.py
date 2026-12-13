from pathlib import Path
import runpy,sys,json,math,hashlib
out=Path(__file__).resolve().parent
r=Path('Data/Regions/bialystok-skorupy').resolve()
old=Path.write_text
def save(p,*args,**kwargs):
    assert p.resolve()==r/'route_start.json'
    return old(out/p.name,*args,**kwargs)
Path.write_text=save
sys.argv=['scripts/export-route.py','--region',r.name]
try:
    runpy.run_path(sys.argv[0],run_name='__main__')
except SystemExit as e:
    if e.code: raise
finally:
    Path.write_text=old
def points(p):
    data=(p/'route_start.json').read_bytes()
    xy=json.loads(data)['points_en']
    print(p.name,hashlib.sha256(data).hexdigest(),len(xy),sum(map(math.dist,xy,xy[1:])),xy[0],xy[-1])
    return xy
a,b=points(r),points(out)
print('max delta m',max(map(math.dist,a,b)))
for i in [1005,1307,1308]:print(i,b[i])

