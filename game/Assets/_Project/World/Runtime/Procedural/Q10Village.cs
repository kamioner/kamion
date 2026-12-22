using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        // Poly Haven diffuse repeats in metres, docs/LICENSES.md (NF brick course).
        static readonly string[] Q10VillageScans = {"painted_plaster_wall","raw_plank_wall","red_brick"};
        static int Q10Scan(int slot) => slot switch { 0 or 6 => 0, 4 => 1, 5 => 2, _ => -1 };
        static float Q10Repeat(int scan) => scan==1 ? 1.87f : scan==2 ? 1.51f : 2f;

        // A circle enclosing the whole 1 x 2 m approach must clear pavement + gravel.
        bool Q10Clear(Vector2 centre)
        {
            foreach(var item in heights.axes)
            {
                var edge=Obj(item);
                float radius=(edge.TryGetValue("half_width_cm",out var width)
                    ? (float)Num(width)*.01f : KtlMargins.HalfWidth(Str(edge["highway"])))+.75f+1.13f;
                Vector2 a=default;
                bool first=true;
                foreach(var pair in Arr(edge["coords_cm4"]))
                {
                    var xy=Arr(pair);
                    var b=new Vector2((float)Num(xy[0])/25f-1024,(float)Num(xy[1])/25f-1024);
                    if(!first)
                    {
                        var d=b-a;
                        float t=d.sqrMagnitude==0 ? 0 : Mathf.Clamp01(Vector2.Dot(centre-a,d)/d.sqrMagnitude);
                        if((centre-(a+d*t)).sqrMagnitude<=radius*radius) return false;
                    }
                    a=b;
                    first=false;
                }
            }
            return true;
        }

        // Stored anchors constrain the actual ground-floor opening, never move the door.
        // WORKING_VALUE: 0.4 m apron, four flush paving strips. No collision or gate.
        bool Q10Approach(string[] entry, BuildingJobs.House house, BuildingJobs.Ring ring,
            List<Vector2> points,List<int> firstRows,List<BuildingJobs.Row> rows,
            List<BuildingJobs.Opening> cells, Geometry paving)
        {
            for(int i=0;i<ring.Count;i++)
            {
                int row=firstRows[ring.First+i];
                if(row<0) continue;
                var plan=rows[row];
                for(int j=0;j<plan.OpeningCount;j++)
                {
                    var cell=cells[plan.FirstOpening+j];
                    if(cell.Material!=3 || cell.Width!=1) continue;
                    Vector2 a=points[ring.First+i];
                    var axis=(points[ring.First+(i+1)%ring.Count]-a).normalized;
                    var door=a+axis*(cell.Left+.5f);
                    var expected=new Vector2((int.Parse(entry[4])-heights.eastCm)*.01f-1024,
                                             (int.Parse(entry[5])-heights.northCm)*.01f-1024);
                    var outward=new Vector2(axis.y,-axis.x);
                    if((expected-door).magnitude>.012f ||
                       (axis-new Vector2(int.Parse(entry[6]),int.Parse(entry[7]))*.0001f).magnitude>.001f ||
                       !Q10Clear(door+outward)) return false;

                    var left=new Vector3[6];
                    var right=new Vector3[6];
                    for(int k=0;k<=5;k++)
                    for(int side=0;side<2;side++)
                    {
                        Vector2 p=door+outward*(k*.4f)+axis*(side-.5f);
                        float ground=Height(p);
                        float y=k==0 ? house.Floor : ground+.024f;
                        if(y-ground>.17f || y-ground<-.01f) return false;
                        var strip=side==0 ? left : right;
                        if(k>0 && Mathf.Abs(y-strip[k-1].y)>(k==1 ? .16f : .07f)) return false;
                        strip[k]=new Vector3(p.x,y,p.y);
                    }
                    var down=Vector3.up*.21f;
                    for(int k=1;k<=5;k++)
                    {
                        var l=left[k-1]; var r=right[k-1];
                        var u=left[k]; var v=right[k];
                        paving.Quad(l,r,v,u);
                        paving.Quad(l,u,u-down,l-down);
                        paving.Quad(v,r,r-down,v-down);
                    }
                    paving.Quad(left[5],right[5],right[5]-down,left[5]-down);
                    return true;
                }
            }
            return false;
        }
    }
}
