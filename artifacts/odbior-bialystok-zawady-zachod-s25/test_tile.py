from pathlib import Path
import json, math
r='bialystok-zawady-zachod'
def read(region,name='roads.graph'):
    return json.loads((Path('Data/Regions')/region/(name+'.json')).read_text(encoding='utf8'))
def ends(region,k,x):
    for e in read(region)['edges']:
        for p in e['geometry'][::len(e['geometry'])-1]:
            if abs(p[k]-x)<.001:
                yield e['osm_way'],p,e['attrs']['oneway']['v']
def test_seams():
    for s,k,x in [('bialystok-bacieczki-polnoc',0,774923),('bialystok-maczka',1,597247),('dk8-wasilkow-01',0,776971)]:
        a,b=list(ends(r,k,x)),list(ends(s,k,x))
        for way,p,d in a:
            print(s,way,p,d,min(((math.dist(p,q),f) for w,q,f in b if w==way),default=None))
        print('only neighbor', [v for v in b if v[0] not in {e[0] for e in a}])
        assert a and b
        assert all(any(w==way and math.dist(p,q)<.001 and f==d for w,q,f in b) for way,p,d in a)
def test_route():
    route=read(r,'route_start')
    print(route.keys())
    assert route['region']==r
