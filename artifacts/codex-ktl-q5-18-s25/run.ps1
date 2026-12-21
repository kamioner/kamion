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
 static float Height(Vector2 v)=>130; // WORKING_VALUE, only for sanity bounds
 static void Require(bool ok){if(!ok) throw new InvalidDataException();}
 static void Run(Dictionary<string,object> graph,int count){
 ContactStrip contact;
 $body
 var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 var vs=(Vector3[])typeof(ContactStrip).GetField("vertices",flags).GetValue(contact);
 var ts=(int[])typeof(ContactStrip).GetField("triangles",flags).GetValue(contact);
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
 Run(graph,edges.Count);
 var rows=Arr(Arr(Obj(edges[0])["profiles_delta_cm"])[0]);
 Arr(Arr(rows[0])[0])[0]=.5;
 try { Run(graph,edges.Count); throw new Exception("accepted fractional cm"); }
 catch(InvalidDataException){ Console.WriteLine("fraction rejected"); }
 }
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


