<#
.SYNOPSIS
  Builds the plugin and makes the release zip for the vatSys launcher.

.DESCRIPTION
  Writes BadVibes-<version>.zip in the dist folder. The zip has BadVibes.dll and
  BadVibes.Core.dll at the root, and nothing else. The version comes from
  Directory.Build.props, and the script checks that the file version and the
  assembly version of both DLLs match it.

  The plugin project references vatSys.exe, so vatSys must be installed. Use
  -VatSysDir if vatSys is not in the default folder.

.EXAMPLE
  .\tools\package-release.ps1
#>
[CmdletBinding()]
param(
    [string]$VatSysDir = "${env:ProgramFiles(x86)}\vatSys"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

[xml]$props = Get-Content (Join-Path $root 'Directory.Build.props')
$version = $props.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'No Version in Directory.Build.props.' }

dotnet build (Join-Path $root 'src\BadVibes\BadVibes.csproj') -c Release "-p:VatSysDir=$VatSysDir"
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$out = Join-Path $root 'src\BadVibes\bin\Release\net472'
$files = 'BadVibes.dll', 'BadVibes.Core.dll'

$expected = [version]"$version.0"
foreach ($f in $files) {
    $path = Join-Path $out $f
    $fileVersion = [version](Get-Item $path).VersionInfo.FileVersion
    $asmVersion = [System.Reflection.AssemblyName]::GetAssemblyName($path).Version
    if ($fileVersion -ne $expected -or $asmVersion -ne $expected) {
        throw "$f has file version $fileVersion and assembly version $asmVersion. Expected $expected."
    }
}

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "BadVibes-$version.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path ($files | ForEach-Object { Join-Path $out $_ }) -DestinationPath $zip

Write-Host "Made $zip"
Write-Host "Tag the release v$version."
