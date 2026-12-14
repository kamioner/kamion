import requests,sys,pathlib,json,csv,hashlib,io,re,html
from PIL import Image,ImageOps
from concurrent.futures import ThreadPoolExecutor
sys.path.insert(0,'tools/refs')
import open_sources as src,gugik_ortho as ort
a=pathlib.Path(__file__).parent
d=pathlib.Path('research/podlasie/miasteczka')
slugs='suchowola korycin janow dabrowa-bialostocka sztabin'.split()
points=[
[(10582,57856),(10660,57865),(12255,57621),(9443,57990),(10785,58291),(1025*10,57500)],
[(9086,44458),(9590,44090),(8900,45100),(8459,44961),(8966,45012),(9507,44422)],
[(22869,46746),(22868,46819),(22400,46800),(23148,46058),(23250,46550),(22900,46200)],
[(34851,65444),(34703,65202),(34386,66324),(35245,65898),(34756,66396),(36035,65496)],
[(10373,67732),(10274,67809),(11800,67300),(8755,68368),(9287,69221),(10100,68100)]]
def fetch(task):
 i,j,title,url,author,lic,link,source,change=task
 f=d/slugs[i]/(j+'.jpg')
 try:
  if not f.exists():
   r=requests.get(url,headers={'User-Agent':src.rc.USER_AGENT},timeout=24)
   r.raise_for_status()
   im=Image.open(io.BytesIO(r.content))
   assert im.convert('L').getextrema()[0]<220
   if im.format=='JPEG':f.write_bytes(r.content)
   else:im.convert('RGB').save(f,quality=92)
  return [f.name,title,author,lic,link,source,url,change,hashlib.sha256(f.read_bytes()).hexdigest()]
 except Exception as e:print(i,j,str(e)[:65])
def process(i):
 slug=slugs[i]
 if str(i) not in (sys.argv[1:] or ['0']):return
 tasks=[]
 for k,((x,y),title) in enumerate(zip(points[i],['centrum','kościół','droga','przemysł','zabudowa' if i==2 else 'paliwa','cerkiew' if i==3 else 'zabudowa'])):
  url=requests.Request('GET',ort.WMS,params=ort.wms_params(ort.shot_bbox_2180(23+x/1e5,53+y/1e5,[600,210,850,460,280,350][k])[0],800)).prepare().url.replace("image%2Fpng","image%2Fjpeg")
  tasks.append((i,'o'+str(k),title,url,ort.ATTRIBUTION,ort.LICENSE,'https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/',ort.WMS,'WMS JPEG'))
 for j in [[10,11,16],[14,15,16,17],[0,1],[15,16],[6,16,17]][i]:
  p=list(json.loads((a/('jan.json' if i==2 else f'{i}.json')).read_bytes())['query']['pages'].values())[j]
  v=p['imageinfo'][0]
  def meta(key):return html.unescape(re.sub('<[^>]*>','',v['extmetadata'].get(key,{}).get('value',''))).strip()
  lic=meta('LicenseShortName')
  if src.rc.normalize_license(lic) in src.rc.LICENSES and meta('Artist'):
   tasks.append((i,'w'+str(j),p['title'],v['thumburl'],meta('Artist'),lic,meta('LicenseUrl'),v['descriptionurl'],'miniatura Commons'))
 with ThreadPoolExecutor(6) as pool:rows=list(filter(None,pool.map(fetch,tasks)))
 print(slug,len(rows))
 with (d/slug/'attribution.csv').open('w',encoding='utf8',newline='') as f:
  w=csv.writer(f);w.writerow('file title author license license_url source_url download changes sha256'.split());w.writerows(rows)




with ThreadPoolExecutor(3) as batch:list(batch.map(process,range(5)))


