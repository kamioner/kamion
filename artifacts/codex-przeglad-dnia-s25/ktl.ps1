$ErrorActionPreference='Stop'
$src=(git show e4cc41469d:game/Assets/_Project/World/Runtime/Procedural/Q10RoadGrade.cs) -join "`n"
if ($args -contains "-Candidate") { $src=Get-Content "$PSScriptRoot/candidate.cs" -Raw }
$src+=@"
namespace UnityEngine {
 public struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} public float magnitude=>MathF.Sqrt(x*x+y*y); }
 public struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;} }
 public static class Mathf {
 public static int FloorToInt(float x)=>(int)MathF.Floor(x);
 public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
 public static float Abs(float x)=>MathF.Abs(x);
 public static float Min(float a,float b)=>MathF.Min(a,b);
 public static float Max(float a,float b)=>MathF.Max(a,b);
 public static float Lerp(float a,float b,float w)=>a+(b-a)*Clamp(w,0,1);
 }
}
public class Probe {
 public static void Check(){
 float Height(Vector2 v)=>(1024-v.x)*.04f;
 var seam=new TileLab.Q10RoadGrade(seam:true);
 seam.Add(new Vector2(1024,0),Height);
 float ground=Height(new Vector2(1019,0));
 var pts=new List<Vector3>{new Vector3(1019,ground+.08f,0)};
 seam.Apply(pts,Height);
 Console.WriteLine($"NMT={ground:F3} raw={ground+.08f:F3} seam={pts[0].y:F3} clearance={pts[0].y-ground:F3}");
 if(pts[0].y<ground) throw new Exception("road below NMT");
 }
}
"@
Add-Type -TypeDefinition $src
[Probe]::Check()

