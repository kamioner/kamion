import requests,sys,pathlib,json
sys.path.insert(0,'tools/refs')
import open_sources as src
a=pathlib.Path(__file__).parent
for i,c in enumerate(['Suchowola','Korycin','Janów, Podlaskie Voivodeship','Dąbrowa Białostocka','Sztabin']):
 f=a/('jan.json' if i==2 else f'{i}.json')
 if not f.exists():
  r=requests.get(src.CM_API,headers={'User-Agent':src.rc.USER_AGENT},params=dict(action='query',**(dict(pageids='17979976|8869458') if i==2 else dict(generator='categorymembers',gcmtitle='Category:'+c,gcmlimit=50)),prop='imageinfo',iiprop='url|extmetadata',iiurlwidth=960,format='json'),timeout=10)
  print(r.status_code)
  if not r.ok:continue
  f.write_bytes(r.content)
 print(i,[(j,p['title'][5:]) for j,p in enumerate(json.loads(f.read_bytes()).get('query',{}).get('pages',{}).values()) if p['title'].lower().endswith('jpg')][:20])

