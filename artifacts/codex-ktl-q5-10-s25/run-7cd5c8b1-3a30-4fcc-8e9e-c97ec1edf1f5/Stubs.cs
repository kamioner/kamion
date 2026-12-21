using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
namespace UnityEngine.TestTools { class UnityTestAttribute:Attribute{} }
namespace Game.World.Import { static class MiniJson {
 public static Dictionary<string,object> Obj(object a)=>null;
 public static object Parse(string s)=>null;
 public static string Str(object s)=>null;
}}
namespace Game.World {
 public class WorldRegionRoot:MonoBehaviour {public string regionId; public double anchorX,anchorY,anchorZ;}
 public class WorldInstanceSet:ScriptableObject {public int[] matrices;}
 public class WorldInstances:MonoBehaviour {public WorldInstanceSet set;}
}
namespace Game.World.Streaming {
 public class TileGraph {public const int Schema=1;public TileGraph(TileGraphData d){}}
 public class TileGraphData {public int schema; public TileData[] tiles;}
 public class TileData {public string id;public int xmin,xmax,ymin,ymax,anchorX;}
 public enum TileState {Loading,Unloaded}
 public class WorldStreamer:MonoBehaviour {
 public static Func<string,byte[],GameObject> KtlRootFactory;
 public static bool KtlOverride;public static string KtlRootOverride;
 public static bool KtlTileAvailable(string s)=>false;
 public static TileLab.KtlCatalog Catalog;
 public static Func<string,byte[],IEnumerator<GameObject>> KtlStages;
 public Transform vehicle;public WorldStreamer Policy;
 public void Init(TileGraph g,int i,WorldRegionRoot r){}
 public bool IsUnavailable(int i)=>false;
 public void SetState(int i,TileState s){}
 public TileState StateOf(string i)=>default;
 public object FrameOf(int i)=>null;
 }
} namespace TileLab { public class KtlCatalog {
 public const string Library="ea0a11b59bc3365d4f0e3f9c2ea37a21c688fbbcb824d66904b29c50d9e686d4";
 public KtlCatalog(string s){} public static byte[] Hash(string s)=>Convert.FromHexString(s);
 public byte[] Read(string id,byte[] hash,System.Threading.CancellationToken t)=>null;
 }
}
namespace TileLab {
 public sealed partial class KtlRoot {
 class ContactStrip {public void Dispose(){}}
 class Geometry {public List<int> points=new();public void Publish(Transform t,Material m,bool b){}}
 static string Vegetation=>"missing";
 void ReturnTextures(){}
 void Roads(BinaryReader r,int i){}
 void Buildings(BinaryReader r,int i){}
 void Points(BinaryReader r,int i){}
 static class TerrainJobs {
 public struct Grid {public NativeArray<int> steps,offsets;public NativeArray<ushort> samples;public int columns,rows,unitsPerMetre;public Vector3 northWest;}
 public static Unity.Jobs.JobHandle Schedule(Grid g,int i,int j,Mesh.MeshData m)=>default;
 public static void Publish(Mesh.MeshDataArray a,Mesh m,ref double ms){}
 }
 }
}
