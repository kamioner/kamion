import json,yaml,math,csv,pathlib
D=pathlib.Path('Data/Regions')
T='dw676-suprasl-02'
tiles=['dw676-suprasl-01',T,'dw676-suprasl-03','bialystok-bagnowka']
routes={}
for tile in tiles:
 d=pathlib.Path(__file__).parent/'staging'/D/tile if tile==T else D/tile
 o=yaml.safe_load((d/'region.yaml').read_text(encoding='utf8'))['origin']
 j=json.loads((d/'route_start.json').read_bytes())
 p=routes[tile]=[(round(x+o['x'],3),round(y+o['y'],3)) for x,y in j['points_en']]
 print(tile,len(p),j['length_m'],p[0],p[-1],j['edge'][0],j['edge'][-1])
for t in tiles[::2]+tiles[3:]:
 print(t,'endpoint distances to 02 (00,01,10,11)',[round(math.dist(routes[t][i],routes[T][k]),3) for i in [0,-1] for k in [0,-1]])
 print('min sample distance',min((round(math.dist(x,y),3),x,y) for x in routes[t] for y in routes[T]))
photos=list(csv.DictReader(open('research/refs-'+T+'/manifest.csv',encoding='utf-8-sig')))
for c in json.loads((D/T/'control_cameras_place.authored.json').read_bytes())['cameras']:
 x,y=c['pos_en']
 print(c['id'],sorted((round(math.dist((782091+x,598271+y),(float(z['E_2180']),float(z['N_2180']))),1),z['plik']) for z in photos)[:3])
print('route_links mentions',next(pathlib.Path('game/Assets/_Project').rglob('route_links.json')).read_bytes().count(T.encode()))

