from pathlib import Path
import json,csv
def read(r):
    return json.loads(Path(f'Data/Regions/{r}/roads.graph.json').read_bytes())
r='bialystok-bagnowka'
g=read(r)
with Path(__file__).with_name('szwy.csv').open('w',newline='') as f:
 w=csv.writer(f)
 w.writerow(['side','neighbor','x','y','way','z_tile','z_neighbor','dz_m','direction_tile','direction_neighbor'])
 for side,other in zip('WSEN',['bialystok-wygoda','bialystok-pieczurki',r+'-sowlany','dw676-suprasl-02']):
    i='WSEN'.index(side)
    def ends(graph):
        nodes={n['id']:n for n in graph['nodes'] if n['xy'[i%2]]==g['bbox'][i]}
        return {(nodes[e[k]]['x'],nodes[e[k]]['y'],e['osm_way']):(nodes[e[k]]['z_terrain'],k if e['attrs'].get('oneway',{}).get('v') in ('yes','1',True) else 'both') for e in graph['edges'] for k in ('from','to') if e[k] in nodes}
    a,b=ends(g),ends(read(other))
    delta=[]
    for key in sorted(a.keys()|b.keys()):
        z,d=a.get(key,(None,None))
        t,h=b.get(key,(None,None))
        diff=None
        if z!=None and t!=None:
            diff=round(t-z,3)
            delta.append(abs(diff))
        w.writerow([side,other,*key,z,t,diff,d,h])
    print(side,len(a),len(b),len(a.keys()&b.keys()),len(delta),max(delta,default=None))

