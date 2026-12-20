$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$p = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$p\csc.exe" /nologo /target:winexe /out:MeowDo.exe /resource:Kitten.png,Kitten.png /r:"$p\WPF\PresentationCore.dll" /r:"$p\WPF\WindowsBase.dll" /r:"$p\WPF\PresentationFramework.dll" /r:System.Xaml.dll /r:System.Security.dll /r:System.Web.Extensions.dll MeowDo.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
