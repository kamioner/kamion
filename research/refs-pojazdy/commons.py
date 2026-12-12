import csv, html, json, re, subprocess, sys
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import urlencode

base = Path('Data/raw/refs/refs-pojazdy')
base.mkdir(parents=True, exist_ok=True)
manifest = Path(__file__).with_name('manifest.csv')

def fetch(url):
    return subprocess.check_output(['curl.exe','-fsS','--max-time','14','-A',
        'KamionReferenceStudy/1.0 (Wikimedia Commons research)',url])

def search(pair):
    key, q = pair
    path = base / (key+'.json')
    if path.exists():
        return
    params = dict(action='query', format='json', generator='search', gsrsearch=q,
        gsrnamespace=6, gsrlimit=40, gsroffset=40 if key=="A" else 80 if key=="B" else 0, prop='imageinfo', iiprop='url|extmetadata|sha1',
        iiurlwidth=250, iiextmetadatafilter='Artist|LicenseShortName|LicenseUrl|Attribution')
    import time
    time.sleep(1.1)
    try:
        data = json.loads(fetch('https://commons.wikimedia.org/w/api.php?'+urlencode(params)))
    except subprocess.CalledProcessError:
        return
    pages = sorted(data.get('query',{}).get('pages',{}).values(),key=lambda x:x['index'])
    rows = {}
    for i,p in enumerate(pages):
        if not p['title'].lower().endswith(('.jpg','.jpeg')):
            continue
        info = p['imageinfo'][0]
        def field(name):
            raw = info['extmetadata'].get(name,{}).get('value','')
            return ' '.join(html.unescape(re.sub('<[^>]+>', '', raw)).split())
        lic = field('LicenseShortName')
        author = field('Artist')
        if not author or not lic.startswith(('CC BY ', 'CC BY-SA ', 'CC0')):
            continue
        rows[key+str(i)] = [info['descriptionurl'],lic,author,field('LicenseUrl'),
            info['thumburl'],info['sha1'],field('Attribution')]
    print(key,len(rows))
    path.write_text(json.dumps(rows))

def download(pair):
    key,url = pair
    path = base / (key+'.jpg')
    if not path.exists():
        try:
            img = fetch(url)
            if img.startswith(b'\xff\xd8'):
                path.write_bytes(img)
        except subprocess.CalledProcessError:
            print(key,'failed')

with ThreadPoolExecutor(1) as pool:
    if len(sys.argv)>1:
        list(pool.map(search,[x.split('=',1) for x in sys.argv[1:]]))
    else:
        with manifest.open(encoding='utf-8-sig') as f:
            list(pool.map(download,[(r['id'],r['miniatura']) for r in csv.DictReader(f)]))
