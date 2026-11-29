[CmdletBinding()]
param([string]$Version = '1.1.1')
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+([-.][A-Za-z0-9.-]+)?$') { throw 'Invalid version.' }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw '.NET Framework x64 C# compiler not found.' }
$bin = Join-Path $PSScriptRoot 'artifacts/bin'
$dist = Join-Path $PSScriptRoot 'artifacts/dist'
New-Item -ItemType Directory -Path $bin, $dist -Force | Out-Null
$common = @('/nologo','/utf8output','/codepage:65001','/target:winexe','/platform:x64','/optimize+', '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll')
$shared = Join-Path $PSScriptRoot 'src/Shared/AssemblyInfo.cs'
$exportSources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src/JcpsExporter') -Filter '*.cs' | ForEach-Object FullName)
$patchSources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src/PatchInstaller') -Filter '*.cs' | ForEach-Object FullName)
$exportOutput = Join-Path $bin 'Niimbot.JcpsExporter.exe'
$patchOutput = Join-Path $bin 'Niimbot.PatchInstaller.exe'
& $compiler @common "/out:$exportOutput" '/r:System.IO.Compression.dll' '/r:System.IO.Compression.FileSystem.dll' $shared @exportSources
if ($LASTEXITCODE -ne 0) { throw 'Exporter build failed.' }
$resource = Join-Path $PSScriptRoot 'src/PatchInstaller/Resources/patch-data.json'
$legacy = Join-Path $PSScriptRoot 'src/PatchInstaller/Resources/legacy-pdf417.json'
& $compiler @common "/out:$patchOutput" "/resource:$resource,patch-data.json" "/resource:$legacy,legacy-pdf417.json" $shared @patchSources
if ($LASTEXITCODE -ne 0) { throw 'Patch installer build failed.' }
Copy-Item -LiteralPath $exportOutput, $patchOutput -Destination $dist -Force
$hashes = @($exportOutput, $patchOutput) | Sort-Object | ForEach-Object {
    ((Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($_))
}
[IO.File]::WriteAllLines((Join-Path $dist 'SHA256SUMS.txt'), [string[]]$hashes, [Text.UTF8Encoding]::new($false))
Write-Output "Built: $exportOutput"
Write-Output "Built: $patchOutput"
Write-Output "Release assets: $dist (two EXEs and SHA256SUMS.txt)"
