using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.World
{
    // Review only. Coordinates relative to the scene centre, with absolute EVRF mesh Y.
    public static class KtlWheelSeam
    {
        public const string South = "podlaskie-092-092", West = "podlaskie-090-108";

        // Union of probe.py cuts on both sides, before and after the profile correction.
        static readonly float[] Knyszyn =
        {
            45.177047f,45.287143f,49.389023f,49.396828f,49.440063f,49.503301f,
            51.742645f,53.600999f,53.719459f,54.088462f,
            1621.360437f,1621.606f,1621.632317f,1623.014374f,1624.451782f,
            1624.478293f,1624.479980f,1624.668312f,1627.297565f,1627.324270f
        };

        public static IEnumerable<float> Stations(string tile)
        {
            if (tile != South && tile != West) throw new ArgumentException(nameof(tile));
            for (int i=1;i<2048;i+=2) yield return i;
            if (tile==West) foreach (float s in Knyszyn) yield return s;
        }

        public static Vector3 Point(string tile,float along,float depth) => tile==South
            ? new Vector3(along-1024,500,depth-1024)
            : new Vector3(depth-1024,500,1024-along);

        public static bool Pass(float a,float b) => Math.Abs(a-b)<=.02f;

        public static void Check(WorldRegionRoot scene, WorldRegionRoot tile, TextWriter csv)
        {
            string id=tile.regionId;
            if (scene.regionId!=(id==South ? "dw678-11" : "knyszyn-w"))
                throw new InvalidDataException("Unexpected scene "+scene.regionId);
            Physics.SyncTransforms();
            int misses=0, failed=0, count=0;
            csv.WriteLine("along,sceneTerrain,ktlTerrain,sceneTop,ktlTop,sceneCollider,ktlCollider,sceneOwner,ktlOwner,sceneLayer,ktlLayer,sceneTriangle,ktlTriangle");
            foreach (float s in Stations(id))
            {
                var a=Hit(s,.05f);
                var b=Hit(s,-.05f);
                count++;
                // Losing both road meshes must not turn a road regression into a terrain pass.
                bool axis=id==West && (s==49.440063f || s==1624.479980f);
                if (axis && (!a.road || !b.road)) misses++;
                else if (a.name==null || b.name==null || float.IsNaN(a.ground) || float.IsNaN(b.ground)) misses++;
                else if (!Pass(a.top,b.top) || !Pass(a.ground,b.ground)) failed++;
                csv.WriteLine(FormattableString.Invariant($"{s:R},{a.ground:R},{b.ground:R},{a.top:R},{b.top:R},{a.name},{b.name},{a.region},{b.region},{a.layer},{b.layer},{a.triangle},{b.triangle}"));
            }
            if (misses+failed!=0)
                throw new InvalidDataException($"{id} pairs={count} missed={misses} over2cm={failed}");

            (float ground,float top,string name,bool road,string region,int layer,int triangle) Hit(float s,float depth)
            {
                float ground=float.NaN, top=float.NegativeInfinity;
                string name=null;
                string region=null;
                int layer=-1, triangle=-1;
                bool road=false;
                var origin=scene.transform.TransformPoint(Point(id,s,depth));
                foreach (var hit in Physics.RaycastAll(origin,Vector3.down,1000,~0,QueryTriggerInteraction.Ignore))
                {
                    var c=hit.collider;
                    var owner=c.GetComponentInParent<WorldRegionRoot>();
                    if (owner!=scene && owner!=tile) continue;
                    float h=scene.transform.InverseTransformPoint(hit.point).y;
                    if (depth>0 ? owner==scene && c.name=="col_terrain" :
                        owner==tile && c.name.StartsWith("NMT",StringComparison.Ordinal)) ground=h;
                    if (h<=top) continue;
                    top=h;
                    name=c.name;
                    region=owner.regionId;
                    layer=c.gameObject.layer;
                    triangle=hit.triangleIndex;
                    // Keep the raw highest hit even for roofs and kerbs. Neither can prove road continuity.
                    road=depth>0 ? Streaming.EdgeClosureRules.HeightPriority(name,owner==scene,hit.normal.y)==2
                        : owner==tile && c.gameObject==tile.gameObject;
                }
                return (ground,top,name,road,region,layer,triangle);
            }
        }
    }
}
