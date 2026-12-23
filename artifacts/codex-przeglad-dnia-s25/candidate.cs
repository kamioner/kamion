using System;
using System.Collections.Generic;
using UnityEngine;

namespace TileLab
{
    sealed class Q10RoadGrade
    {
        // WORKING_VALUE local NMT tangent plane over the crossing and shoulder,
        // blended to the original profile over the following 3 m.
        const float Radius=5.5f, Blend=3, Cell=16;
        readonly bool seam;

        public Q10RoadGrade(bool seam=false) => this.seam=seam;

        readonly Dictionary<(int,int),List<(Vector2 centre,float y,float dx,float dz)>> cells=new();

        static int Index(float metres)=>Mathf.FloorToInt(metres/Cell);

        public void Add(Vector2 p,Func<Vector2,float> height)
        {
            float Slope(float x,float z)
            {
                float x0=Mathf.Clamp(p.x-x,-1024,1024), z0=Mathf.Clamp(p.y-z,-1024,1024);
                float x1=Mathf.Clamp(p.x+x,-1024,1024), z1=Mathf.Clamp(p.y+z,-1024,1024);
                float span=Mathf.Abs(x1-x0)+Mathf.Abs(z1-z0);
                return span>0 ? (height(new Vector2(x1,z1))-height(new Vector2(x0,z0)))/span : 0;
            }
            var plane=(p,height(p)+.08f,seam ? 0 : Slope(Radius,0),seam ? 0 : Slope(0,Radius));
            for(int i=Index(p.x-Radius-Blend);i<=Index(p.x+Radius+Blend);i++)
            for(int j=Index(p.y-Radius-Blend);j<=Index(p.y+Radius+Blend);j++)
            {
                if(!cells.TryGetValue((i,j),out var list))
                    cells[(i,j)]=list=new List<(Vector2,float,float,float)>();
                list.Add(plane);
            }
        }

        public void Apply(List<Vector3> points,Func<Vector2,float> height)
        {
            for(int i=0;i<points.Count;i++)
            {
                var p=points[i];
                if(!cells.TryGetValue((Index(p.x),Index(p.z)),out var planes)) continue;
                float sum=0,weights=0,amount=0;
                foreach(var plane in planes)
                {
                    float x=p.x-plane.centre.x,z=p.z-plane.centre.y;
                    float w=Mathf.Clamp((Radius+Blend-new Vector2(x,z).magnitude)/Blend,0,1);
                    amount=Mathf.Max(amount,w);
                    sum+=w*(plane.y+plane.dx*x+plane.dz*z);
                    weights+=w;
                }
                if(weights==0) continue;
                // Cut strips can overlap beyond a tile. Both sides share the crossing
                // height, but their one-sided NMT gradients and junctions differ.
                if(seam)
                {
                    float floor=Mathf.Min(p.y,height(new Vector2(p.x,p.z)));
                    points[i]=new Vector3(p.x,Mathf.Max(floor,Mathf.Lerp(p.y,sum/weights,amount)),p.z);
                    continue;
                }
                float border=1024-Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z));
                float nmt=height(new Vector2(p.x,p.z));
                // Never lower a vertex below NMT (nor deeper than its raw legacy height),
                // and avoid snapping seam-adjacent legacy shoulders upward out of alignment.
                float target=Mathf.Max(sum/weights,Mathf.Min(p.y,nmt));
                points[i]=new Vector3(p.x,Mathf.Lerp(p.y,target,amount*Mathf.Clamp((border-2)/2,0,1)),p.z);
            }
        }
    }
}
