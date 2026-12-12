"""B-141. Modern loft body.py, geom.py, a6_export.frames, cab-driver."""
from math import *
import numpy as np
import sys
import re
from pathlib import Path
out = Path(__file__).parent
before = '--before' in sys.argv
if not before:
    shader = Path('game/Assets/_Project/Rendering/Shaders/TruckGlass.shader').read_text(encoding='utf8')
    assert '_WetWiperLeftBlade, refill, true)' in shader
    assert '_WetWiperRightBlade, refill, false)' in shader
    linear, quadratic = map(float, re.search(r'outer \+= u \* \(([\d.]+) \+ ([\d.]+) \* u\)', shader).groups())
    corner, width = map(float, re.search(r'end \+= ([\d.]+) \* blade.w \* smoothstep\(blade.z, blade.z \+ ([\d.]+), r2\)', shader).groups())
eye = np.array([-.55,.45,2.50])
def front(x,z,h=0):
    r=np.interp(z,[1.84,1.925,3.14],[.38,.36,.34])
    w=1.245-r
    a=asin(w/(10-r))
    y=1.4-(z-1.225)*tan(radians(1.5))-10
    s=abs(x)-10*sin(a)
    if s<=0:
        a=asin(abs(x)/10)
        w,r=0,10
    else:
        y+=(10-r)*cos(a)
        a+=s/r
    n=np.array([copysign(sin(a),x),cos(a),0])
    return np.array([copysign(w,x),y,z])+(r+h)*n,n

def pixel(p):
    x,y,z=p-eye
    a=radians(6)
    return np.array([960,540])+540/tan(radians(35))*np.array([x,-z*cos(a)-y*sin(a)])/(y*cos(a)-z*sin(a))

for side,x,sweep in [('L',-1,72),('R',-.08,95)]:
    base=front(x,1.9)[0]
    n=front(x,1.94)[1]
    t=np.cross(n,[0,0,1])
    up=np.array([0,0,1])
    frame=np.array([t,up,n])
    verts=[base+h*n+r*(t*cos(a)-up*sin(a)) for a in np.arange(16)*pi/8
           for r,h in [(.022,.0025),(.022,.025),(.018,.029)]]
    pivot=(np.min(verts,0)+np.max(verts,0))/2
    def blade(d,h=0):
        return frame@(front(x+d,2.031+.016*d/.86,h)[0]-pivot)
    start,tip=blade(.06),blade(.88)
    print(side,start,tip)
    def glass(pt):
        # Ray through rubber centre at foot height. Crown radius 10 m + glass offset.
        v=pt-eye
        slope=tan(radians(1.5))
        y=eye[1]-1.4+(eye[2]-1.225)*slope+10
        b=v[1]+v[2]*slope
        k=max(np.roots([v[0]**2+b*b,2*(eye[0]*v[0]+y*b),eye[0]**2+y*y-10.004**2]))
        return eye+k*v
    for f in [0,.5,1]:
        a=radians(sweep*f)
        rot=np.array([[cos(a),-sin(a),0],[sin(a),cos(a),0],[0,0,1]])
        pt=pivot+frame.T@rot@blade(.88,.004)
        hit=glass(pt)
        q=rot.T@frame@(hit-pivot)
        print(f,pixel(pt),q, 'dr',hypot(*q[:2])-hypot(*tip[:2]),'angle',degrees(atan2(q[1],q[0])-atan2(tip[1],tip[0])))


        # Back-project a 160px crop, including overscan for R at rest.
        j,i=np.mgrid[-80:80:.5,-80:80:.5]
        u,v=(pixel(pt)[:,None,None]+[i,j]-np.array([960,540])[:,None,None])*tan(radians(35))/540
        c,s=cos(radians(6)),sin(radians(6))
        ray=np.array([u,c-v*s,-s-v*c])
        k=1.
        for _ in range(7):
            X,Y,Z=eye[:,None,None]+k*ray
            k=(1.4-(Z-1.225)*tan(radians(1.5))-10+np.sqrt(10.004**2-X**2)-eye[1])/ray[1]
        P=(frame[:2]@(eye[:,None,None]+k*ray-pivot[:,None,None]).reshape(3,-1)).reshape(2,*i.shape)
        A=np.array([.05822 if side=='L' else .05996,.13212])
        B=np.array([.84908 if side=='L' else .87967,.14737])
        direction=(B-A)/np.linalg.norm(B-A)
        offset=A@np.array([-direction[1],direction[0]])
        r2=np.sum(P**2,axis=0)
        angle=np.degrees(np.arctan2(P[1],P[0])-atan2(*direction[::-1])-np.arcsin(offset/np.sqrt(r2)))
        def smooth(x):
            z=np.clip(x,0,1)
            return z*z*(3-2*z)
        limit=B@B
        end=sweep
        if side=='L' and not before:
            u=np.clip(angle/sweep,0,1)
            limit=limit+u*(linear+quadratic*u)
            end=end+corner*smooth((r2-B@B)/width)
        phase=acos(1-2*f)/(2*pi)
        crossing=np.arccos(1-2*np.clip(angle/sweep,0,1))/(2*pi)
        # Park immediately after return, otherwise outbound in Fast, full rain.
        clear=1-.55*.8*crossing if f==0 else smooth(1+(sweep*f-np.clip(angle,0,sweep))/2)*(1-.55*.8*np.maximum(0,phase-crossing))
        mask=smooth(.5+(limit-r2)/.036)*smooth(.5+angle/4)*smooth(.5+(end-angle)/4)*clear
        inside=mask>=.5
        dist=np.hypot(i,j)[inside!=inside[160,160]].min()
        print('signed px',-dist if inside[160,160] else dist)
        rgb=np.stack([mask*150,60+mask*155,90+mask*150],axis=-1)
        # Show both edges of the last rubber span (body.wiper_blade, foot).
        edges=[]
        for d in [.675,.88]:
            centre,normal=front(x+d,2.031+.016*d/.86)
            tangent=frame.T@(blade(min(.88,d+.205))-blade(d-.205))
            g=np.cross(normal,tangent)
            g*=copysign(.012/np.linalg.norm(g),g[2])
            edges.append([pixel(pivot+frame.T@rot@frame@(centre+.004*normal+sign*g-pivot))-pixel(pt)
                          for sign in (-1,1)])
        for p0,p1 in [*zip(*edges),edges[1]]:
            delta=p1-p0
            frac=np.clip(((i-p0[0])*delta[0]+(j-p0[1])*delta[1])/(delta@delta),0,1)
            rgb[np.hypot(i-p0[0]-frac*delta[0],j-p0[1]-frac*delta[1])<.55]=[255,218,87]
        col,row=np.rint(160+2*np.linspace(*edges[1],101)).astype(int).T
        print('foot min',mask[row,col].min(), 'edge angles',angle[row,col][::100])
        if side=='L' and f==1 and not before:
            assert mask[row,col].min() >= .5, 'left reversal outside 50% contour'
        rgb[abs(np.hypot(i,j)-3)<.5]=[255,90,30]
        with (out/f'{side}{int(2*f)}.ppm').open('wb') as file:
            file.write(b'P6\n320 320\n255\n'+rgb.astype('uint8').tobytes())