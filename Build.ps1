param([string]$OutDir = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$OutDir = [IO.Path]::GetFullPath($OutDir)
$null = New-Item -ItemType Directory -Force $OutDir
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$app = Join-Path $OutDir 'Aufgabenmatrix-Portabel.exe'
$setup = Join-Path $OutDir 'Aufgabenmatrix-Setup.exe'
$flags = @('/nologo', '/codepage:65001', '/target:winexe', '/optimize+', "/win32manifest:$root\App.manifest", "/win32icon:$root\Aufgabenmatrix.ico")
& $csc @flags "/out:$app" /reference:System.Web.Extensions.dll "$root\Aufgabenmatrix.cs" "$root\UpdateDienst.cs"
if ($LASTEXITCODE -ne 0) { throw 'App-Build fehlgeschlagen.' }
& $csc @flags "/out:$setup" "/resource:$app,Aufgabenmatrix.App" "$root\Setup.cs"
if ($LASTEXITCODE -ne 0) { throw 'Setup-Build fehlgeschlagen.' }
