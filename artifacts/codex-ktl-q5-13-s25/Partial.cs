using System;
using System.IO;
using UnityEngine;
namespace TileLab {
public sealed partial class KtlRoot {
 const string Vegetation="missing";
 static void Require(bool ok){if(!ok)throw new InvalidDataException();}
 static void End(BinaryReader r)=>Require(r.BaseStream.Position==r.BaseStream.Length);
 static void Release(UnityEngine.Object o)=>throw new Exception();
 T Own<T>(T o)=>throw new Exception();
 Material Surface(string label, Color c)=>throw new Exception();
 public static GameObject Build(string id,byte[] bytes)=>throw new Exception();
}}
