using System;
using System.IO;
using TileLab;
using static Game.World.Import.MiniJson;
class Probe {
 static void Main(string[] args) {
 var c=new KtlCatalog(args[0]);
 var hash=KtlCatalog.Hash(KtlCatalog.Library);
 int ok=0,fail=0,unlisted=0;
 foreach(var file in Directory.EnumerateFiles(args[0],"*.ktl")) {
 string id=Path.GetFileNameWithoutExtension(file);
 if(!c.Contains(id)){Console.WriteLine("unlisted "+id);unlisted++;continue;}
 try {
 var data=c.Read(id,hash,default);
 var tile=new KtlReader.Tile(data,2,1,hash);
 if(id=="podlaskie-055-095") {
 for(int i=0;i<tile.Info.SectionCount;i++){
 var s=tile[i]; var raw=new byte[s.RawBytes]; tile.Read(i,raw);
 Console.WriteLine($"{id} type={s.Type} count={s.Count} raw={raw.Length}");
 if(s.Type==1 || s.Type==7)Console.WriteLine(System.Text.Encoding.UTF8.GetString(raw,0,Math.Min(260,raw.Length)));
 if(s.Type==5)Console.WriteLine(BitConverter.ToString(raw,0,Math.Min(160,raw.Length)));
 }
 }
 ok++;
 }catch(Exception e){Console.WriteLine(id+" "+e.Message);fail++;}
 }
 Console.WriteLine($"verified={ok} rejected={fail} unlisted={unlisted}");
 }
}
