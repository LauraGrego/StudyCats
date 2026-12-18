$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /out:StudyCats.exe /resource:Cats.png,Cats.png /resource:Cats.xaml,Cats.xaml "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\System.Xaml.dll" Cats.cs
if ($LASTEXITCODE) { throw "Build failed" }
& .\StudyCats.exe --check | Out-Null
if ($LASTEXITCODE) { throw "Check failed" }

