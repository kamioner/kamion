from pathlib import Path
from urllib.request import urlretrieve
from urllib.parse import quote
D=Path(__file__).parent
base='https://mapy.geoportal.gov.pl/wss/service/PZGIK/PRG/WFS/AdministrativeBoundaries?SERVICE=WFS&VERSION=2.0.0&REQUEST=GetFeature&TYPENAMES=ms:'
for file,layer in [('woj','A01_Granice_wojewodztw'),('pow','A02_Granice_powiatow'),('gm','A03_Granice_gmin')]:
    target=D/(file+'.xml')
    if not target.exists():
        urlretrieve(base+layer+'&SRSNAME=EPSG:2180&BBOX=498410,672070,734230,833420,urn:ogc:def:crs:EPSG::2180',target)
    print(file,target.stat().st_size,target.read_bytes().count(b'<ms:JPT_KOD_JE>20'))
