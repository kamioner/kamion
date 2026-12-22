using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        // Poly Haven diffuse repeats in metres, docs/LICENSES.md (NF brick course).
        internal const string Q10VillageDir = "Q10Village";
        internal const string Q10VillageEntries = "entries.csv";
        internal const int Q10VillageScanBytes = 174776;
        static readonly string[] Q10VillageScans = {"painted_plaster_wall","raw_plank_wall","red_brick"};
        static int Q10Scan(int slot) => slot switch { 0 or 6 => 0, 4 => 1, 5 => 2, _ => -1 };
        static float Q10Repeat(int scan) => scan==1 ? 1.87f : scan==2 ? 1.51f : 2f;

        internal static void ValidateQ10Village(string vegetationRoot)
        {
            string folder = Path.Combine(vegetationRoot, Q10VillageDir);
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException($"Missing {Q10VillageDir} directory: {folder}");
            string entries = Path.Combine(folder, Q10VillageEntries);
            if (!File.Exists(entries))
                throw new FileNotFoundException($"Missing {Q10VillageDir} entries file: {entries}", entries);
            if (new FileInfo(entries).Length == 0)
                throw new InvalidDataException($"Empty {Q10VillageDir} entries file: {entries}");
            foreach (string scan in Q10VillageScans)
            {
                string file = Path.Combine(folder, scan + ".bc1");
                if (!File.Exists(file))
                    throw new FileNotFoundException($"Missing {Q10VillageDir} scan file: {file}", file);
                long length = new FileInfo(file).Length;
                if (length != Q10VillageScanBytes)
                    throw new InvalidDataException($"Invalid {Q10VillageDir} scan size ({length} != {Q10VillageScanBytes}): {file}");
            }
        }

        internal static void CopyQ10Village(string sourceVegetation, string destVegetation)
        {
            ValidateQ10Village(sourceVegetation);
            string src = Path.Combine(sourceVegetation, Q10VillageDir);
            string dst = Path.Combine(destVegetation, Q10VillageDir);
            Directory.CreateDirectory(dst);
            File.Copy(Path.Combine(src, Q10VillageEntries), Path.Combine(dst, Q10VillageEntries), true);
            foreach (string scan in Q10VillageScans)
            {
                string name = scan + ".bc1";
                File.Copy(Path.Combine(src, name), Path.Combine(dst, name), true);
            }
            ValidateQ10Village(destVegetation);
        }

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

        // TerrainJobs.Patch fan interpolation, including arbitrary positions and apexes.
        float Q10Ground(Vector2 en)
        {
            float x=en.x+1024,z=1024-en.y;
            int p=(int)z/64*32+(int)x/64,d=heights.steps[p];
            int i=(int)x/d*d,j=(int)z/d*d;
            float u=(x-i)/(float)d,v=(z-j)/(float)d;
            float H(int a,int b)=>heights.Node(a/2,b/2)*.01f;

            bool top=j>0 && j%64==0 && heights.steps[p-32]<d;
            bool left=i>0 && i%64==0 && heights.steps[p-1]<d;
            bool bottom=j+d<2048 && (j+d)%64==0 && heights.steps[p+32]<d;
            bool right=i+d<2048 && (i+d)%64==0 && heights.steps[p+1]<d;
            // Project the point from the opposite vertex onto the split edge.
            float Fan(int ax,int az,int bx,int bz,float along,float depth,bool split,bool vertical=false)
            {
                if(depth>=1) return H(ax,az);
                float t=Mathf.Clamp01(along/(1-depth));
                int step=split ? 2 : d;
                int k=System.Math.Min(d/step-1,(int)(t*d/step));
                int dx=vertical ? 0 : step;
                int dz=step-dx;
                float edge=Mathf.Lerp(H(bx+k*dx,bz+k*dz),H(bx+(k+1)*dx,bz+(k+1)*dz),t*d/step-k);
                return Mathf.Lerp(edge,H(ax,az),depth);
            }
            if ((top && left) || (bottom && right))
            {
                if (u>=v) return top ? Fan(i+d,j+d,i,j,u-v,v,true)
                    : Fan(i,j,i+d,j,v,1-u,true,true);
                return left ? Fan(i+d,j+d,i,j,v-u,u,true,true)
                    : Fan(i,j,i,j+d,u,1-v,true);
            }
            if (u+v<=1) return left ? Fan(i+d,j,i,j,v,u,true,true)
                : Fan(i,j+d,i,j,u,v,top);
            return right ? Fan(i,j+d,i+d,j,u+v-1,1-u,true,true)
                : Fan(i+d,j,i,j+d,u+v-1,1-v,bottom);
        }

        // Stored anchors constrain the actual ground-floor opening, never move the door.
        // WORKING_VALUE: 0.4 m apron, four flush paving strips. No collision or gate.
        bool Q10Approach(string[] entry, BuildingJobs.House house, BuildingJobs.Ring ring,
            List<Vector2> points,List<int> firstRows,List<BuildingJobs.Row> rows,
            List<BuildingJobs.Opening> cells, Geometry paving)
        {
            int extra=int.Parse(entry[8]);
            for(int i=0;i<ring.Count;i++)
            {
                if(extra>=0 && extra!=i) continue;
                int row=firstRows[ring.First+i];
                if(row<0) continue;
                var plan=rows[row];
                // authored_overrides: fill only an empty door bay between existing
                // windows. Commit the new row only after all ground checks pass.
                if(extra>=0)
                {
                    if(plan.OpeningCount!=2 || house.Trim==0) return false;
                    var first=cells[plan.FirstOpening];
                    var last=cells[plan.FirstOpening+1];
                    float start=(first.Left+first.Width+last.Left-1)*.5f;
                    if(first.Material!=2 || last.Material!=2 || start<first.Left+first.Width+.2f ||
                       start+1.2f>last.Left || (house.Eave-house.Floor)/house.Floors<2.15f) return false;
                    plan.FirstOpening=cells.Count;
                    plan.OpeningCount=3;
                    cells.Add(first);
                    cells.Add(new BuildingJobs.Opening { Left=start, Width=1, Height=2.15f,
                        Sill=house.Floor-house.Ground, Material=3 });
                    cells.Add(last);
                }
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
                        float ground=Q10Ground(p);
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
                    if(extra>=0) rows[row]=plan;
                    return true;
                }
            }
            return false;
        }
    }
}
