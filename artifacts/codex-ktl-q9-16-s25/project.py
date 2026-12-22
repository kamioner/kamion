import csv,sys,struct,math
from pathlib import Path
import numpy as np
out=Path(__file__).parent
tmp=out/"scratch"
q=Path("../../../artifacts/codex-ktl-q8-odbior-s25/photos")
import re
def camera(tile):
    road=tile=="109-078"
    key=tile+("-road" if road else "")+"-High-"
    lines=(q/("road.txt" if road else "cameras.txt")).read_text(encoding="utf-8-sig").splitlines()
    poses=[re.findall(r"-?\d+\.\d+",l) for l in lines if l.startswith(key)]
    assert len(poses)==2 and poses[0]==poses[1]
    eye,aim=np.array(poses[0],float).reshape(2,3)
    def unit(v):return v/np.linalg.norm(v)
    z=unit(aim-eye)
    x=unit(np.cross([0,1,0],z))
    return eye,np.array([x,np.cross(z,x),z])
with (out/(sys.argv[1]+".csv")).open("w",newline="",encoding="utf8") as f:
    write=csv.writer(f).writerow
    write("tile,index,id,part,function,roof,height,plan,triangles,openings,rise,zero_area_roof,input,emitted,visible_proxy,reason,px,roof_px,glass_px,visible_unity".split(","))
    for path in sorted(tmp.glob("*.mesh")):
        tile=path.stem
        rows=list(csv.reader(path.with_suffix(".csv").open(encoding="utf8")))
        eye,basis=camera(tile)
        mesh=np.fromfile(path,dtype=[("id","i4"),("mat","i4"),("v","f4",(3,3))])
        p=(mesh["v"]-eye)@basis.T
        assert np.all((p[:,:,2]>0).all(1)|(p[:,:,2]<0).all(1))
        p[:,:,:2]=p[:,:,:2]/p[:,:,2:]*360*math.sqrt(3)+[640,360]
        p[:,:,2]=1/p[:,:,2]
        ids=np.full((720,1280),-1)
        depth=np.zeros(ids.shape)
        seen=set()
        inside=set()
        for k,tri in enumerate(p):
            if tri[0,2]<1/3500:continue
            x0,y0=np.maximum(0,np.floor(tri[:,:2].min(0))).astype(int)
            x1,y1=np.minimum([1280,720],np.ceil(tri[:,:2].max(0))).astype(int)
            if x1<=x0 or y1<=y0:continue
            i=mesh["id"][k]
            inside.add(i)
            a,b,c=tri
            u,v=b-a,c-a
            det=u[0]*v[1]-u[1]*v[0]
            if det>=0:continue
            y,x=np.ogrid[y0:y1,x0:x1]
            x=x+.5-a[0];y=y+.5-a[1]
            s=(x*v[1]-y*v[0])/det
            t=(y*u[0]-x*u[1])/det
            z=a[2]+s*u[2]+t*v[2]
            mask=(s>=0)&(t>=0)&(s+t<=1)
            if not mask.any():continue
            seen.add(i)
            d=depth[y0:y1,x0:x1]
            mask &= z>d
            d[mask]=z[mask]
            ids[y0:y1,x0:x1][mask]=k
        # Sample the decoded NMT along pixel rays at <= 1 m intervals.
        grid=np.fromfile(path.with_suffix(".grid"),"<i4").reshape(1025,1025)*.01
        before=set(mesh["id"][ids[ids>=0]])
        yy,xx=np.where(ids>=0)
        for start in range(0,len(xx),128):
            y,x=yy[start:start+128],xx[start:start+128]
            rays=np.stack([(x+.5-640)/(360*math.sqrt(3)),(y+.5-360)/(360*math.sqrt(3)),np.ones(len(x))],1)@basis
            delta=rays/depth[y,x,None]
            steps=int(np.ceil(np.linalg.norm(delta,axis=1).max()))
            a,b,c=(eye+delta[:,None,:]*(np.arange(steps)/steps)[None,:,None]).T
            u,v=np.clip((a+1024)/2,0,1024),np.clip((1024-c)/2,0,1024)
            i,j=np.minimum(1023,u.astype(int)),np.minimum(1023,v.astype(int))
            u-=i;v-=j
            h=(1-v)*((1-u)*grid[j,i]+u*grid[j,i+1])+v*((1-u)*grid[j+1,i]+u*grid[j+1,i+1])
            blocked=(h>b).any(0)
            ids[y[blocked],x[blocked]]=-1
        hits=mesh[ids[ids>=0]]
        summary=[]
        for i,row in enumerate(rows):
            assert int(row[7])==sum(mesh["id"]==i)
            m=hits["mat"][hits["id"]==i]
            reason="context" if row[6]=="context" else "outside" if i not in inside else "no_front_sample" if i not in seen else "occluded_buildings" if i not in before else "terrain" if not len(m) else "sample"
            values=[len(m),int(np.isin(m,[1,7]).sum()),int((m==2).sum())]
            write([tile,*row,1,int(int(row[7])>0),int(bool(len(m))),reason,*values,"UNVERIFIED"])
            summary.append((*values,i))
        print(tile,len(rows),len(mesh),len(hits),sum(a>0 for a,*_ in summary),sorted(summary,reverse=True)[:5])
