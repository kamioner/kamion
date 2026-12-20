using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text;
using System.Text.RegularExpressions;
var dir="artifacts/codex-audyt-k02-sprzatanie-s25/";
var root="game/Assets/_Project/";
var u="C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data/";
var lib="../../../game/Library/";
var refs=Directory.GetFiles(u+"Managed/UnityEngine","*.dll")
.Concat(Directory.GetFiles(lib+"ScriptAssemblies","*.dll").Where(x=>!Path.GetFileName(x).StartsWith("Game.")))
.Concat(Directory.GetFiles(lib+"PackageCache","nunit.framework.dll",SearchOption.AllDirectories).Take(1))
.Concat(new[]{u+"Managed/Newtonsoft.Json.dll",u+"NetStandard/ref/2.1.0/netstandard.dll"})
.Concat(Directory.GetFiles(u+"NetStandard/compat/2.1.0/shims/netfx","*.dll"))
.Select(x=>MetadataReference.CreateFromFile(x));
var opt=new CSharpParseOptions(LanguageVersion.CSharp9,preprocessorSymbols:"UNITY_5_3_OR_NEWER UNITY_EDITOR UNITY_EDITOR_WIN UNITY_STANDALONE_WIN UNITY_STANDALONE UNITY_6000_0_OR_NEWER UNITY_6000_3_OR_NEWER UNITY_2022_2_OR_NEWER UNITY_INCLUDE_TESTS ENABLE_INPUT_SYSTEM ENABLE_LEGACY_INPUT_MANAGER".Split());
var trees=Directory.GetFiles(root,"*.cs",SearchOption.AllDirectories).AsParallel().Select(x=>CSharpSyntaxTree.ParseText(File.ReadAllText(x),opt,x.Replace('\\','/')[root.Length..],Encoding.UTF8)).ToArray();
var c=CSharpCompilation.Create("Offline",trees,refs,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,allowUnsafe:true));
var errors=c.Emit(Stream.Null).Diagnostics.Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
Console.WriteLine($"{trees.Length} files, {errors.Length} errors");
foreach(var e in errors)Console.WriteLine(e);
if(args.Contains("graph")){
var rows=trees.AsParallel().Select(t=>{
var model=c.GetSemanticModel(t);
var deps=new HashSet<string>();
foreach(var n in t.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>()){
var s=model.GetSymbolInfo(n).Symbol;
if(s is IAliasSymbol a)s=a.Target;
if(s==null || s is INamespaceSymbol)continue;
if(s is IMethodSymbol && s.ContainingType?.ToString()=="Game.Gameplay.CargoFit")deps.Add("FITCALL");
foreach(var l in s.OriginalDefinition.Locations)
if(l.SourceTree is {} src && src!=t && src.FilePath.StartsWith("Gameplay/"))deps.Add(src.FilePath);
}
foreach(var d in t.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>()){
for(var b=model.GetDeclaredSymbol(d)?.BaseType;b!=null;b=b.BaseType)
if(b.ToString() is "UnityEngine.MonoBehaviour" or "UnityEngine.ScriptableObject")deps.Add("UNITY");
}
return (t.FilePath+" "+string.Join(" ",deps.Order())).TrimEnd();
});
File.WriteAllLines(dir+"graph.txt",rows.Order());
}
Environment.ExitCode=errors.Length==0?0:1;
