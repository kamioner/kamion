from pathlib import Path
import osmium as o,pyproj,json,networkx as nx
from shapely.geometry import LineString,box,mapping,Point
p=Path(__file__).parent
T=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
B=box(781067,597247,783115,599295)
F=[];G=nx.DiGraph()
def save(obj,g):
    if g.intersects(B):
        F.append(dict(type='Feature',id=obj.type_str()+str(obj.id),properties=dict(obj.tags),geometry=mapping(g)))
for x in o.FileProcessor('Data/raw/osm/podlaskie-261108.osm.pbf').with_locations().with_filter(o.filter.KeyFilter('highway','traffic_sign','barrier','building','landuse','amenity','public_transport','railway')):
    if x.is_node():
        if 23.206<x.lon<23.24 and 53.165<x.lat<53.185:save(x,Point(T(x.lon,x.lat)))
    elif x.is_way() and len(x.nodes)>1 and 23.18<x.nodes[0].lon<23.27 and 53.14<x.nodes[0].lat<53.21:
        g=LineString([T(n.lon,n.lat) for n in x.nodes]);save(x,g)
        if x.tags.get('ref')=='676' or x.tags.get('name') in ['Rondo Janusza Kochana','Władysława Raginisa','Supraślska']:
            for u,v in zip(list(x.nodes),list(x.nodes)[1:]):
                if x.tags.get('oneway')!='-1':G.add_edge(u.ref,v.ref,w=x.id)
                if x.tags.get('oneway') not in ('yes','1') and x.tags.get('junction')!='roundabout':G.add_edge(v.ref,u.ref,w=x.id)
(p/'osm.json').write_text(json.dumps(dict(type='FeatureCollection',crs=dict(type='name',properties=dict(name='EPSG:2180')),features=F),ensure_ascii=False),encoding='utf8')
for a,b in [(1328547583,518601635),(674080046,249686131)]:
    H=nx.line_graph(G)
    def edge(w):return next(e for e in H if G.edges[e]['w']==w)
    print(list(dict.fromkeys(G.edges[e]['w'] for e in nx.shortest_path(H,edge(a),edge(b)))))
