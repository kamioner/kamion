from kv import *
def pool():
 return {str(a[0]):a for ext in ['photo','street','pano','extra','local','archive'] for f in sorted(D.glob('*.'+ext)) for a in json.loads(f.read_text())}
def inside(k,a):
 _,x,y,u,v=R[k]
 return x<=a[1]<=u and y<=a[2]<=v
def pano(k):
 _,x,y,u,v=R[k]
 bbox=T.transform_bounds(x,y,u,v,direction='INVERSE')
 res=S.get('https://api.panoramax.xyz/api/search',params=dict(bbox=','.join(f'{v:.6f}' for v in bbox),limit=100),timeout=15)
 res.raise_for_status()
 out=[]
 for r in res.json()['features']:
  p=r['properties']
  if p.get('license')!='CC-BY-SA-4.0' or not p.get('geovisio:producer'):continue
  a,b=T.transform(*r['geometry']['coordinates'][:2])
  out.append(['px'+r['id'],round(a,1),round(b,1),'https://panoramax.xyz/#pic='+r['id'],r['assets']['sd']['href'],p['geovisio:producer'],'CC BY-SA 4.0','https://creativecommons.org/licenses/by-sa/4.0/',p['datetime'],r['assets']['thumb']['href']])
 (D/(k+'.pano')).write_text(json.dumps(out))
if __name__=='__main__':
 P=pool()
 for k in R:
  if sum(inside(k,a) for a in P.values())<15 and not (D/(k+'.pano')).exists():
   try:pano(k)
   except Exception as e: print(k,str(e)[:70])
 P=pool()
 print(len(P),sum(sum(inside(k,a) for a in P.values())>=15 for k in R))

