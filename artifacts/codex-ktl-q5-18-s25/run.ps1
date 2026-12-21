$p='game/Assets/_Project/World/Runtime/Procedural'
$d="$PSScriptRoot/probe"
New-Item -ItemType Directory -Force $d | Out-Null
Copy-Item "$p/../MiniJson.cs","$p/ContactStrip.cs" $d
$r=Get-Content "$p/RoadJobs.cs" -Raw
$r.Substring($r.IndexOf('namespace'),$r.IndexOf('[BurstCompile')-$r.IndexOf('namespace')).Insert(0,"using UnityEngine;`n")+'}}' | Set-Content "$d/Road.cs"
$s=Get-Content "$p/KtlSurfaces.cs" -Raw
$q=Get-Content "$p/TileGeometry.cs" -Raw
$body=$s.Substring($s.IndexOf('var edges=Arr'),$s.IndexOf('contact.Attach')-$s.IndexOf('var edges=Arr'))
$quad=$q.Substring($q.IndexOf('public void Quad'),$q.IndexOf('public void House')-$q.IndexOf('public void Quad'))
@"
using UnityEngine;
using static Game.World.Import.MiniJson;
namespace TileLab;
class Geometry {
 public List<Vector3> points=new();
 public List<int> indices=new();
 $quad
}
class Probe {
 static readonly int[] hits=new int[68];
 static double maxError;
 static void ProbeSeam(Vector3[] vs,int[] ts,int north){
 if(north!=57676700 && north!=57471900) return;
 Vector3 offset=new Vector3(1008.8f,0,north==57676700?1024:-1024);
 for(int i=0;i<ts.Length;i+=3){
 var a=vs[ts[i]]+offset;
 if(Math.Abs(a.x)>15 || Math.Abs(a.z)>15) continue;
 var b=vs[ts[i+1]]+offset-a;
 var c=vs[ts[i+2]]+offset-a;
 double Cross(Vector3 u,Vector3 v)=>u.z*(double)v.x-u.x*(double)v.z;
 int n=0;
 foreach(int sign in new[]{-1,1})
 foreach(float along in new[]{-.05f,.05f})
 for(int k=0;k<=16;k++,n++){
 float t=k/16f;
 var d=sign*Vector3.Lerp(new Vector3(2.59f,0,1.30f),new Vector3(3.32f,0,1.66f),t)
       +along*new Vector3(.45f,0,-.89f)-a;
 double u=Cross(d,c)/Cross(b,c),v=Cross(b,d)/Cross(b,c);
 if(u<0 || v<0 || u+v>1) continue;
 hits[n]++;
 double expected=122.47-(sign<0 ? .17 : 0)*Math.Clamp((t-.12)/.92,0,1);
 maxError=Math.Max(maxError,Math.Abs(a.y+u*b.y+v*c.y-expected));
 }
 }
 }
 static float Height(Vector2 v)=>130; // WORKING_VALUE, only for sanity bounds
 static void Require(bool ok){if(!ok) throw new InvalidDataException();}
 static void Run(Dictionary<string,object> graph,int count,int north){
 ContactStrip contact;
 $body
 var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 var vs=(Vector3[])typeof(ContactStrip).GetField("vertices",flags).GetValue(contact);
 var ts=(int[])typeof(ContactStrip).GetField("triangles",flags).GetValue(contact);
 ProbeSeam(vs,ts,north);
 int g=0,roadIndex=0;
 for(int i=0;i<ts.Length;i++){
   bool outer=i%24<6 || i%24>=18;
   var mesh=outer?gravel:pavement;
   Require(vs[ts[i]].Equals(mesh.points[mesh.indices[outer?g++:roadIndex++]]));
 }
 Require(g==gravel.indices.Count && roadIndex==pavement.indices.Count);
 Console.WriteLine(count+" edges, matched triangles "+ts.Length/3+" gravel "+g/3);
 }
 static void Main(string[] args){
 foreach(var path in args){
 var graph=Obj(Parse(File.ReadAllText(path)));
 var edges=Arr(graph["edges"]);
 Run(graph,edges.Count,int.Parse(Path.GetFileNameWithoutExtension(path)));
 var rows=Arr(Arr(Obj(edges[0])["profiles_delta_cm"])[0]);
 Arr(Arr(rows[0])[0])[0]=.5;
 try { Run(graph,edges.Count,int.Parse(Path.GetFileNameWithoutExtension(path))); throw new Exception("accepted fractional cm"); }
 catch(InvalidDataException){ Console.WriteLine("fraction rejected"); }
 }
 Console.WriteLine("single hits "+hits.Count(h=>h==1)+" / 68, max error m "+maxError);
 Require(hits.All(h=>h==1) && maxError<.03);
 }
}
"@ | Set-Content "$d/Program.cs"
$edit=Get-Content 'game/Assets/_Project/Tests/EditMode/KtlFactoryTests.cs' -Raw
$play=Get-Content 'game/Assets/_Project/Tests/PlayMode/KtlFactoryPlayTests.cs' -Raw
$tests=$edit.Substring($edit.IndexOf('[Test]'),$edit.IndexOf('[Test]',$edit.IndexOf('[Test]')+1)-$edit.IndexOf('[Test]'))
$tests+=$play.Substring($play.IndexOf('[UnityTest]'),$play.IndexOf('[UnityTest]',$play.IndexOf('[UnityTest]')+1)-$play.IndexOf('[UnityTest]'))
@"
using UnityEngine;
using NUnit.Framework;
using Object=UnityEngine.Object;
using IEnumerator=System.Collections.IEnumerator;
namespace TileLab;
class UnityTestAttribute:Attribute {}
class KtlRoot {public static GameObject Build(string id,byte[] data)=>throw new NotSupportedException();}
class Tests {
$tests
}
"@ | Set-Content "$d/Tests.cs"
$libs='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data/Managed/UnityEngine'
@"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
<ItemGroup><Reference Include="$libs/UnityEngine.CoreModule.dll"/><Reference Include="$libs/UnityEngine.PhysicsModule.dll"/><Reference Include="$libs/../../Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/nunit.framework.dll"/></ItemGroup>
</Project>
"@ | Set-Content "$d/probe.csproj"
$files=(Get-ChildItem "$PSScriptRoot/*.json").FullName
dotnet run --project $d -- $files
