using System;
using System.IO;
using UnityEngine;
using Game.World.Streaming;
namespace TileLab {
 public sealed partial class KtlRoot {
 static void Check(bool b){if(!b)throw new Exception("seam assertion");}
 static void Main(string[] args){
 foreach(bool north in new[]{true,false}){
 string id=north?"podlaskie-092-092":"podlaskie-090-108";
 var tile=new KtlReader.Tile(File.ReadAllBytes(Path.Combine(args[0],id+".ktl")),2,1,KtlCatalog.Hash(KtlCatalog.Library));
 using var r=Section(tile,3,out int count);
 Check(r.ReadUInt32()==count);
 var pixels=new Color32[Side*Side]; var faces=new int[Side*Band];
 Rasterize(r,count,tile.Info.EastCm,tile.Info.NorthCm,pixels,faces,north);
 SetWeights(pixels,faces,north);
 var masks=SceneMasks(id);
 Check(masks.Length==513*4);
 var glb=Convert.FromBase64String(File.ReadAllLines(args[1])[north?0:1]);
 Check(glb.AsSpan().SequenceEqual(masks));
 for(int lod=0;lod<4;lod++){
 var reload=SceneMasks(id);
 for(int j=0;j<=2048;j++){
 float along=(j/2048f*512+.5f)/513;
 float x=Math.Clamp(along*513-.5f,0,512);
 int lo=(int)x,hi=Math.Min(lo+1,512);
 for(int c=0;c<4;c++){
 float actual=reload[4*lo+c]+(x-lo)*(reload[4*hi+c]-reload[4*lo+c]);
 int left=j/4,right=Math.Min(512,left+1);
 float expected=glb[4*left+c]+(j%4)*.25f*(glb[4*right+c]-glb[4*left+c]);
 Check(Math.Abs(actual-expected)<.01f);
 }
 }
 }
 int active=0,stops=0;
 for(int j=0;j<Side;j++){
 int prev=255;
 for(int k=0;k<=Band;k++){
 var c=pixels[north?(Side-1-k)*Side+j:j*Side+Side-1-k];
 Check(c.a<=prev && (k!=0||c.a==255) && (k!=Band||c.a==0));
 if(k<Band && faces[j*Band+k]!=faces[j*Band]) Check(c.a==0);
 if(c.a>0) active++;
 if(c.a==0 && prev>0 && k<Band) stops++;
 prev=c.a;
 }}
 Console.WriteLine($"{id} faces={count} edge=1024/1024 active={active} parcelStops={stops} bytes={masks.Length}");
 }
 var test=new Color32[Side*Side];var ids=new int[Side*Band];ids[1]=7;SetWeights(test,ids,false);
 Check(test[Side-1].a==255 && test[Side-2].a==0 && test[Side-3].a==0);
 Check(SceneWeight(-1)==1 && SceneWeight(16)==.5f && SceneWeight(32)==0 && SceneMasks("other")==null);
 Console.WriteLine("A/B/A and endpoints PASS");
 }
 }
}
