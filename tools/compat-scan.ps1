<#
.SYNOPSIS
    Read-only compatibility scan of the vatSys plugins that are installed with BadVibes.

.DESCRIPTION
    Lists the plugin assemblies in the vatSys program folder and in each profile, decompiles each unique build
    with ilspycmd, and counts the places where a plugin touches what BadVibes also uses: hotkeys, label and strip
    items, the profile files Labels.xml and Strips.xml, Harmony patches, menus, the clipboard and the selected track.
    The scan changes nothing in vatSys or in the profiles. It writes only to the output folder.

.EXAMPLE
    dotnet tool install ilspycmd --tool-path .\.tools
    .\tools\compat-scan.ps1 -IlSpy .\.tools\ilspycmd.exe -Output $env:TEMP\badvibes-compat
#>
param(
    [Parameter(Mandatory)] [string] $IlSpy,
    [Parameter(Mandatory)] [string] $Output,
    [string] $VatSysPlugins = "${env:ProgramFiles(x86)}\vatSys\bin\Plugins",
    [string] $Profiles = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'vatSys Files\Profiles')
)

$ErrorActionPreference = 'Stop'

# Libraries that plugins ship with them. They are not plugins, so the scan skips them.
$libraries = '^(0Harmony|Newtonsoft\.Json|Serilog.*|System\..*|Microsoft\..*|HtmlAgilityPack|NAudio.*|YamlDotNet|IndexRange|OpenTelemetry.*|OpenTK.*|SkiaSharp.*|BadVibes.*)$'

$touchpoints = [ordered]@{
    Hotkey       = 'AddMessageFilter|RegisterHotKey|ProcessCmdKey|SetWindowsHookEx|GetAsyncKeyState'
    LabelStrip   = 'GetCustomLabelItem|GetCustomStripItem'
    ProfileFiles = 'Labels\.xml|Strips\.xml'
    Harmony      = 'HarmonyPatch|PatchAll|HarmonyPrefix|HarmonyPostfix'
    Menu         = 'AddCustomMenuItem'
    Clipboard    = 'Clipboard\.'
    SelectTrack  = 'SelectedTrack =|SelectOrDeselectTrack|SelectedGroundTrack ='
}

$roots = @([pscustomobject]@{ Name = '(program folder)'; Path = $VatSysPlugins })
if (Test-Path $Profiles) {
    $roots += Get-ChildItem $Profiles -Directory | ForEach-Object { [pscustomobject]@{ Name = $_.Name; Path = Join-Path $_.FullName 'Plugins' } }
}

New-Item -ItemType Directory -Force $Output | Out-Null
$builds = @{}
foreach ($root in $roots | Where-Object { Test-Path $_.Path }) {
    foreach ($dll in Get-ChildItem $root.Path -Recurse -Filter *.dll) {
        if ([IO.Path]::GetFileNameWithoutExtension($dll.Name) -match $libraries) { continue }
        $key = $dll.BaseName + '_' + (Get-FileHash $dll.FullName).Hash.Substring(0, 10)
        if (-not $builds.ContainsKey($key)) {
            $builds[$key] = [pscustomobject]@{ Build = $key; Profiles = @(); Path = $dll.FullName }
            & $IlSpy -p -o (Join-Path $Output $key) $dll.FullName *> $null
        }
        $builds[$key].Profiles += $root.Name
    }
}

$builds.Values | Sort-Object Build | ForEach-Object {
    $files = Get-ChildItem (Join-Path $Output $_.Build) -Recurse -Filter *.cs -ErrorAction SilentlyContinue
    $row = [ordered]@{ Build = $_.Build; Profiles = ($_.Profiles | Sort-Object -Unique) -join ', ' }
    foreach ($name in $touchpoints.Keys) {
        $row[$name] = ($files | Select-String -Pattern $touchpoints[$name] | Measure-Object).Count
    }
    [pscustomobject]$row
} | Format-Table -AutoSize | Out-String -Width 250

Write-Host "Decompiled source is in $Output. Read each non-zero touchpoint against docs/compatibility.md."
