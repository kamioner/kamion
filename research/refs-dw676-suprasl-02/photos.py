import requests,time,pathlib
d=pathlib.Path('Data/raw/refs/refs-dw676-suprasl-02')
for i,u in enumerate(['https://api.panoramax.xyz/api/search?bbox=23.20661,53.16504,23.23898,53.18449&limit=100','https://commons.wikimedia.org/w/api.php?action=query&list=geosearch&gsnamespace=6&gscoord=53.175%7C23.223&gsradius=1500&gslimit=100&format=json']+['https://api.kartaview.org/2.0/photo/?lat=%s&lng=%s&radius=500&itemsPerPage=100&page=1'%xy for xy in [(53.167,23.208),(53.171,23.216),(53.178,23.229),(53.181,23.236),(53.168,23.226),(53.175,23.209)]]):
    try:
        r=requests.get(u,headers={'User-Agent':'ReferenceSurvey/1.0'},timeout=6)
        print(i,r.status_code,len(r.content))
        (d/f'search{i}.json').write_bytes(r.content)
    except requests.RequestException:print(i,'error')
    time.sleep(.65)
