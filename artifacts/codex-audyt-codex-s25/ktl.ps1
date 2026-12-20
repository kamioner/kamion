$src=Get-Content game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs
$dst=Join-Path $PSScriptRoot 'KtlProbe.cs'
@('using System.IO; using System.Globalization;','static class KtlProbe {') + $src[1617..1619] + $src[1623..1648] + $src[1690..1756] + @('public static void Test(){',
'var data=new byte[]{75,84,76,49};',
'System.Console.WriteLine("KTL1 4B: "+(KtlRejectReason(data)??"accepted"));',
'System.Console.WriteLine("KTL2 4B: "+(KtlRejectReason(new byte[]{75,84,76,50})??"accepted"));','}}') | Set-Content $dst
dotnet run --project $PSScriptRoot
