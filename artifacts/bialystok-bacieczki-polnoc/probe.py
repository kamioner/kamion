import sys
sys.path.insert(0,"tools/worldgen")
from roads import pipeline as p
for r in (None,2,4,6,8,10,12,15):
 net,*_=p.build_network("bialystok-bacieczki-polnoc")
 if r: net.nodes['n2178985542']['override']={'curb_radius':r}
 j=next(x for x in p.J.build_junctions(net,[]) if 'n2178985542' in x.nodes)
 print(r,j.nodes,j.trims,[a.key for a in j.arms])
