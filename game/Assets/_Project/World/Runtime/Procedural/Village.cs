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

        public static int[] ProbeStoreys(bool tagged)
        {
            var house=new BuildingJobs.House { RingCount=1 };
            var cells=new List<BuildingJobs.Opening>();
            var rows=new List<BuildingJobs.Row>();
            Plan(ref house,"sample",0,"house","",7.5f,0,0,float.NaN,
                new BuildingJobs.Ring { Count=4 },new(){new(0,0),new(14,0),new(14,9),new(0,9)},
                p=>10+p.y/9,new(){-1,-1,-1,-1},rows,cells,tagged);
            int doors=0,upper=0;
            for (int i=0;i<rows.Count;i++)
            {
                var row=rows[i];
                for(int j=0;j<row.OpeningCount;j++)
                {
                    var c=cells[row.FirstOpening+j];
                    if(c.Material==3) doors++;
                    if(i%house.Floors>0 && c.Material==2) upper++;
                }
            }
            return new[]{house.Floors,rows.Count,doors,upper,house.Ground<10 && house.Floor==11 &&
                house.Plinth>11 && house.Ridge==18.5f ? 1 : 0};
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

        public static int Variant(string id,uint part) => (int)(Style(id,part)>>30);

        static uint Style(string id,uint part)
        {
            unchecked
            {
                uint h=2166136261;
                foreach (char c in id) h=(h^c)*16777619;
                h=(h^part)*16777619;
                h=(h^(h>>16))*2246822519u;
                h^=h>>13;
                return h;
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
            List<BuildingJobs.Row> rows,List<BuildingJobs.Opening> openings, bool fromStoreys=false)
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
            // Keep the module stable. Independent bits select finish, covering and slope.
            uint style=Style(id,part);
            int variant=(int)(style>>30);
            int finish=(int)(style&3);
            float floor=float.IsNaN(datum) ? high : Mathf.Max(high,datum);
            float peak=ridge>eave && eave>0 ? ridge : height;
            bool pitched=roof=="" || roof=="1030" || roof=="gabled";
            float slope=kind==Kind.Utility ? .16f : kind==Kind.House && (style&24)==0 ? .12f : .28f;
            float rise=Mathf.Min(width*slope,peak*.38f);
            float wall=eave>0 && eave<=peak ? eave : peak-rise;
            if (!pitched || (eave<=0 && wall<2.5f)) wall=peak;
            else if (eave<=0 && kind!=Kind.House) wall=Mathf.Min(peak,Mathf.Max(3.1f,wall));
            // Invert the BDOT exporter only for tagged heights. Preserve measured eaves.
            int floors=kind==Kind.House && fromStoreys
                ? Mathf.Clamp(Mathf.RoundToInt((height-1.5f)/3),1,3) : 1;
            if (eave<=0 && pitched)
            {
                if (kind==Kind.House) wall=Mathf.Max(wall,Mathf.Min(peak,2.65f*floors));
                // Low pitch for the shallow utility module, keeping the source ridge.
                else if (kind==Kind.Utility && variant==1) wall=Mathf.Min(peak,Mathf.Max(3.1f,peak-width*.12f));
                else if (kind==Kind.Utility && variant==3) wall=Mathf.Min(peak,Mathf.Max(3.1f,peak-width*.27f));
            }
            floors=Mathf.Min(floors,Mathf.Max(1,Mathf.FloorToInt(wall/2.5f)));
            house.Ground=low-.25f;
            house.Floor=floor;
            house.Plinth=floor+.32f;
            house.Trim=finish==0 || (style&4)==0 ? 6 : 4;
            house.Eave=floor+wall;
            house.Ridge=floor+peak;
            house.Across=across;
            house.RidgeOffset=(min+max)*.5f;
            house.Wall=kind switch
            {
                Kind.Barn => 4,
                Kind.Utility => finish==0 ? 4 : finish==3 ? 0 : 5,
                _ => finish==0 && floors==1 ? 4 : finish==2 ? 6 : 0
            };
            house.Roof=(style&16)!=0 ? 7 : 1;
            house.Floors=floors;
            var module=Modules[4*(int)kind+variant];
            float span=module[module.Length-1].X+module[module.Length-1].Width+.45f;
            for (int i=0;i<ring.Count;i++)
            {
                float length=(Point(i+1)-Point(i)).magnitude;
                bool entrance=i==front;
                if (length<2) continue;
                // A single entrance group. Trim peripheral bays on short edges.
                float centre=span*.5f;
                if (entrance && length<span)
                    foreach (var cell in module)
                        if (cell.Material==3) { centre=cell.X+cell.Width*.5f; break; }
                int firstRow=rows.Count;
                for (int level=0;level<floors;level++)
                {
                    int first=openings.Count;
                    float offset=level==0 ? floor-house.Ground : 0;
                    foreach (var cell in module)
                    {
                        bool door=cell.Material==3;
                        if (door && !entrance && level==0) continue;
                        float left=length*.5f-centre+cell.X;
                        bool upper=door && level>0;
                        float sill=upper ? .9f : cell.Sill, h=upper ? 1.3f : cell.Height;
                        if (left<.2f || left+cell.Width>length-.2f || sill+h>wall/floors) continue;
                        openings.Add(new BuildingJobs.Opening {
                            Left=left, Width=cell.Width, Sill=offset+sill,
                            Height=h, Material=upper ? 2 : cell.Material });
                    }
                    // Short gables can lose both peripheral bays.
                    if (first==openings.Count && kind==Kind.House && length>=3 && wall/floors>=2.4f)
                        openings.Add(new BuildingJobs.Opening { Left=(length-1.2f)*.5f, Width=1.2f,
                            Sill=offset+.9f, Height=1.3f, Material=2 });
                    // WORKING_VALUE. A high service window on blind farm walls, or a
                    // second bay in the free span beyond a single central window.
                    // Keep the gate group and residential modules intact.
                    if (!entrance && kind!=Kind.House && wall>=2.8f && length>=4 &&
                        openings.Count-first<=1)
                    {
                        float startX=first==openings.Count ? 0 :
                            openings[first].Left+openings[first].Width+.9f;
                        if (length-startX>=3.2f)
                            openings.Add(new BuildingJobs.Opening {
                                Left=(startX+length-1.6f)*.5f, Width=1.6f,
                                Sill=offset+1.55f, Height=1f, Material=2 });
                    }
                    rows.Add(new BuildingJobs.Row { FirstOpening=first,OpeningCount=openings.Count-first });
                }
                if (rows[firstRow].OpeningCount>0) firstRows[ring.First+i]=firstRow;
            }
        }
    }
}
