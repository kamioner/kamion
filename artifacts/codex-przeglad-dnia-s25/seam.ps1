$ErrorActionPreference='Stop'
$src=Get-Content game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs -Raw
$i=$src.IndexOf('public bool PrepareResume(')
$j=$src.IndexOf("}",$src.IndexOf('System.Array.Clear(Policy.ResumeTiles',$i))
$code='using System;
public class Probe {
 public class Pose { public double east,north; }
 public class DriveCheckpoint { public string regionId="A"; public Pose tractor=new Pose{east=1}, trailer=new Pose{east=-7}; }
 public Probe Graph=>this; public Probe Policy=>this; public Probe settings=>this;
 public int IndexOf(string id)=>0;
 public int[][] Neighbors={new[]{1},new[]{0}};
 public bool[] ResumeTiles=new bool[2];
 public bool IsUnavailable(int tile)=>tile==1;
 public object FrameOf(int tile)=>tile==0 ? this:null;
 public double marginM=50;
 public bool Contains(int tile,double x,double y)=>tile==0 ? x>=0 : x<=0;
 public double SegmentDistanceTo(int i,double a,double b,double c,double d)=>0;
 '+$src.Substring($i,$j-$i+1)+'}'
Add-Type -TypeDefinition $code
$p=[Probe]::new()
$point=[Probe+DriveCheckpoint]::new()
$ready=$p.PrepareResume($point)
"Unavailable neighbour, trailer 7 m inside: ready=$ready"
if($ready){throw 'unsafe restore'}
$point.trailer.east=9
if(!$p.PrepareResume($point)){throw 'unrelated missing tile blocks resume'}
