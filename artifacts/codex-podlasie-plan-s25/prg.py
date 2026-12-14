from pathlib import Path
from urllib.request import urlretrieve

D=Path(__file__).parent
base='https://mapy.geoportal.gov.pl/wss/service/PZGIK/PRG/WFS/AdministrativeBoundaries?SERVICE=WFS&VERSION=2.0.0&REQUEST=GetFeature&TYPENAMES=ms:'
for file,layer in [('woj','A01_Granice_wojewodztw'),('pow','A02_Granice_powiatow'),('gm','A03_Granice_gmin')]:
    target=D/(file+'.xml')
    if not target.exists():
        bbox='53.1,23.1,53.2,23.2,urn:ogc:def:crs:EPSG::4326' if file=='woj' else '498410,672070,734230,833420,urn:ogc:def:crs:EPSG::2180'
        urlretrieve(base+layer+'&BBOX='+bbox+'&SRSNAME=EPSG:2180',target)
    print(file,target.stat().st_size,target.read_bytes().count(b'<ms:JPT_KOD_JE>20'))

