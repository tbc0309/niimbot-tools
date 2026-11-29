[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path $PSScriptRoot 'artifacts\tests'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Recurse -Filter '*.cs' | ForEach-Object FullName)
$sources += @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tests') -Filter '*.cs' | ForEach-Object FullName)
$exe = Join-Path $output 'NiimbotTools.Tests.exe'
$resource = Join-Path $PSScriptRoot 'src\PatchInstaller\Resources\patch-data.json'
& $compiler /nologo /utf8output /codepage:65001 /target:exe /platform:x64 /optimize+ /main:NiimbotTools.Tests.TestProgram "/out:$exe" "/resource:$resource,patch-data.json" "/resource:$(Join-Path $PSScriptRoot 'src/PatchInstaller/Resources/legacy-pdf417.json'),legacy-pdf417.json" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll @sources
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
& $exe
if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
