from pathlib import Path
import json,requests,pyproj,html,re,sys,math,time
D=Path(__file__).parent
R=json.loads((D/'regions.json').read_text('utf8'))
T=pyproj.Transformer.from_crs(4326,2180,always_xy=True)
S=requests.Session()
S.headers.update({'User-Agent':'PodlasieRefs/1.0 (local geography research)'})
centers={k:((x+u)/2,(y+v)/2) for k,(_,x,y,u,v) in R.items()}
def fetch(k):
 x,y=centers[k]
 lon,lat=T.transform(x,y,direction='INVERSE')
 q=dict(action='query',generator='geosearch',ggsnamespace=6,ggscoord=f'{lat:.6f}|{lon:.6f}',ggsradius=1460,ggslimit=50,colimit=50,prop='coordinates|imageinfo',iiprop='url|extmetadata|mime',iiextmetadatafilter='Artist|LicenseShortName|LicenseUrl|DateTimeOriginal',format='json')
 res=S.get('https://commons.wikimedia.org/w/api.php',params=q,timeout=12)
 if res.status_code==429:time.sleep(int(res.headers.get('Retry-After',60))+1)
 if not res.ok:print(res.status_code,res.text[:120],res.headers.get('Retry-After'));return
 data=res.json()
 if 'query' not in data: print(k,data.get('error',{}).get('code'));return
 out=[]
 for p in data['query']['pages'].values():
  i=p.get('imageinfo',[{}])[0]
  if i.get('mime')!='image/jpeg' or not p.get('coordinates'):continue
  def val(key):return ' '.join(html.unescape(re.sub('<[^>]*>','',i['extmetadata'].get(key,{}).get('value',''))).split())
  lic=val('LicenseShortName')
  if not re.fullmatch('CC0|CC BY(-SA)? [0-9.]+',lic) or not val('Artist'):continue
  c=p['coordinates'][0]
  a,b=T.transform(c['lon'],c['lat'])
  out.append([p['pageid'],round(a,1),round(b,1),i['descriptionurl'],i['url'],val('Artist'),lic,val('LicenseUrl'),val('DateTimeOriginal')])
 (D/(k+'.local')).write_text(json.dumps(out),'utf8')
 print(k,len(out))

for k,n,g,c in json.loads((D/'summary.json').read_text()):
 if n==15 or (D/(k+'.local')).exists() or (D/(k+'.photo')).exists():continue
 try:fetch(k)
 except Exception as e: print(str(e)[:70])
 time.sleep(5)
