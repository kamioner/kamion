using System;
using System.Collections.Generic;
using UnityEngine;

namespace TileLab
{
    // All typology thresholds, dimensions and inferred slopes are WORKING_VALUE.
    public static partial class Village
    {
#if UNITY_EDITOR
        public static float[] ProbeEnvelope()
        {
            var points=new System.Collections.Generic.List<UnityEngine.Vector2>
                { new(0,0),new(16,0),new(16,7),new(0,7) };
            var ring=new BuildingJobs.Ring { Count=4 };
            var house=new BuildingJobs.House { RingCount=1 };
            var cells=new System.Collections.Generic.List<BuildingJobs.Opening>();
            Village.Plan(ref house,"sample",0,"barn","1030",6,4,6,float.NaN,ring,points,
                p=>10+p.y/7,new(){-1,-1,-1,-1},new(),cells);
            return new[] {house.Ground,house.Eave,house.Ridge,house.RidgeOffset,
                cells.Exists(c=>c.Width==3.15f) ? 1f : 0f};
        }
#endif

        public enum Kind { House, Barn, Utility, Other }

        readonly struct Cell
        {
            public readonly float X, Width, Sill, Height;
            public readonly int Material;
            public Cell(float x,float width,float sill,float height,int material)
            {
                X=x; Width=width; Sill=sill; Height=height; Material=material;
            }
        }

        public static int Variant(string id,uint part)
        {
            unchecked
            {
                uint h=2166136261;
                foreach (char c in id) h=(h^c)*16777619;
                h=(h^part)*16777619;
                h=(h^(h>>16))*2246822519u;
                h^=h>>13;
                return (int)(h>>30);
            }
        }

        public static Kind Classify(string function,float length,float width)
        {
            switch (function)
            {
                case "budynki mieszkalne": case "house": case "residential": return Kind.House;
                case "barn": return Kind.Barn;
                case "shed": case "farm_auxiliary": return Kind.Utility;
                case "budynki produkcyjne, usługowe i gospodarcze dla rolnictwa":
                    return length>=12 && length>=width*1.6f ? Kind.Barn : Kind.Utility;
                default: return Kind.Other;
            }
        }

        public static void Plan(ref BuildingJobs.House house, string id,uint part,string function,
            string roof,float height,float eave,float ridge,float datum, BuildingJobs.Ring ring,
            List<Vector2> points,Func<Vector2,float> terrain,List<int> firstRows,
            List<BuildingJobs.Row> rows,List<BuildingJobs.Opening> openings)
        {
            Vector2 Point(int i) => points[ring.First+i%ring.Count];
            Vector2 axis=Vector2.right;
            int front=0;
            float longest=0, low=float.PositiveInfinity, high=float.NegativeInfinity;
            for (int i=0;i<ring.Count;i++)
            {
                Vector2 a=Point(i), edge=Point(i+1)-a;
                float length=edge.magnitude;
                if (length>longest) { front=i; longest=length; axis=edge/length; }
                int samples=Mathf.Clamp(Mathf.CeilToInt(length/2),1,1024);
                for (int j=0;j<samples;j++)
                {
                    float y=terrain(a+edge*((float)j/samples));
                    low=Mathf.Min(low,y);
                    high=Mathf.Max(high,y);
                }
            }
            Vector2 across=new(-axis.y,axis.x);
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            float start=min,end=max;
            for (int i=0;i<ring.Count;i++)
            {
                float u=Vector2.Dot(Point(i),axis), v=Vector2.Dot(Point(i),across);
                min=Mathf.Min(min,v); max=Mathf.Max(max,v);
                start=Mathf.Min(start,u); end=Mathf.Max(end,u);
            }
            float width=max-min, lengthM=end-start;
            Kind kind=Classify(function,lengthM,width);
            bool rural=kind!=Kind.Other && house.RingCount==1 && width>=2 && lengthM>=2 &&
                (kind!=Kind.House || (height<=10.5f && lengthM<=25 && width<=20));
            if (!rural) return;
            int variant=Variant(id,part);
            float floor=float.IsNaN(datum) ? high : Mathf.Max(high,datum);
            float peak=ridge>eave && eave>0 ? ridge : height;
            bool pitched=roof=="" || roof=="1030" || roof=="gabled";
            float rise=Mathf.Min(width*(kind==Kind.Utility ? .16f : .28f),peak*.38f);
            float wall=eave>0 && eave<=peak ? eave : peak-rise;
            if (!pitched || (eave<=0 && wall<2.5f)) wall=peak;
            else if (eave<=0 && kind!=Kind.House) wall=Mathf.Min(peak,Mathf.Max(3.1f,wall));
            house.Ground=low-.25f;
            house.Eave=floor+wall;
            house.Ridge=floor+peak;
            house.Across=across;
            house.RidgeOffset=(min+max)*.5f;
            house.Wall=kind==Kind.Barn ? 4 : kind==Kind.Utility ? 5 : variant%2==0 ? 0 : 6;
            house.Roof=variant>=2 ? 7 : 1;
            house.Floors=1;
            var module=Modules[4*(int)kind+variant];
            float span=module[module.Length-1].X+module[module.Length-1].Width+.45f;
            for (int i=0;i<ring.Count;i++)
            {
                float length=(Point(i+1)-Point(i)).magnitude;
                bool entrance=i==front;
                if (length<2) continue;
                int first=openings.Count;
                // A single entrance group. Trim peripheral bays on short edges.
                float centre=span*.5f;
                if (entrance && length<span)
                    foreach (var cell in module)
                        if (cell.Material==3) { centre=cell.X+cell.Width*.5f; break; }
                foreach (var cell in module)
                {
                    if (cell.Material==3 && !entrance) continue;
                    float left=length*.5f-centre+cell.X;
                    if (left<.2f || left+cell.Width>length-.2f || cell.Sill+cell.Height>wall) continue;
                    openings.Add(new BuildingJobs.Opening {
                        Left=left, Width=cell.Width,
                        Sill=floor-house.Ground+cell.Sill, Height=cell.Height, Material=cell.Material });
                }
                if (openings.Count==first) continue;
                firstRows[ring.First+i]=rows.Count;
                rows.Add(new BuildingJobs.Row { FirstOpening=first,OpeningCount=openings.Count-first });
            }
        }
    }
}
