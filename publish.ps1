# CMU 200 Control - control software for the R&S CMU 200 radio communication tester
# Copyright (c) 2026 Wim Huyghe
# Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
# SPDX-License-Identifier: MIT
#
# Builds CMU 200 Control for 64-bit and 32-bit Windows, each in two variants, into the folder "publish" - every build is ONE file, Cmu200Control.exe
# (single-file publish: the help file, the license and the native libraries are inside the exe):
#   x64-self-contained       64 bit, fully portable: contains the .NET runtime, nothing has to be installed
#   x64-framework-dependent  64 bit, application only (small), needs the .NET 10 Desktop Runtime x64
#   x86-self-contained       32 bit, fully portable
#   x86-framework-dependent  32 bit, application only (small), needs the .NET 10 Desktop Runtime x86
# Run:  powershell -ExecutionPolicy Bypass -File publish.ps1            (add -Screenshots to remake the pictures of the help file first)
# Test version, one build only:  publish.ps1 -OutName test -Only x64-self-contained
param([string]$OutName = 'publish', [switch]$Screenshots, [string]$Only = '')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'source\Cmu200Control\Cmu200Control.csproj'
$helpImg = Join-Path $root 'source\Cmu200Control\Help\img'
$out = Join-Path $root $OutName

if ($Screenshots) {
    Write-Host '=== pictures for the help file'
    dotnet build $project -c Release -nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $exe = Join-Path $root 'source\Cmu200Control\bin\Release\net10.0-windows\Cmu200Control.exe'
    $tmp = Join-Path $env:TEMP 'cmu200_help_shots'
    if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
    # the groups of pictures at the same time, each in its own process
    foreach ($part in @('spectrum', 'long', 'time,signal', 'power,response', 'generator,unit', 'analysis', 'layout', 'dialogs', 'markers', 'audio', 'tests', 'disk', 'persistence', 'w:filter', 'w:amplifier'), @('w:reflection', 'w:impedance', 'w:mixer', 'w:noise source', 'w:noise figure', 'w:phase noise', 'w:intermodulation', 'w:iq', 'mask', 'replay', 'report'), @('w:transceiver', 'w:fm receiver', 'w:selectivity', 'w:stability', 'stack', 'calibration', 'sweeps')) {
        $p = foreach ($g in $part) { Start-Process -FilePath $exe -ArgumentList @('--shots', "`"$tmp`"", '--only', "`"$g`"") -PassThru }
        $p | Wait-Process -Timeout 300
    }
    if (-not (Get-ChildItem $tmp -Filter *.png)) { throw "Making the pictures failed, see $tmp" }
    New-Item -ItemType Directory $helpImg -Force | Out-Null
    Copy-Item (Join-Path $tmp '*.png') $helpImg -Force
    # only the pictures that the help file shows go into the exe
    $html = [IO.File]::ReadAllText((Join-Path $helpImg '..\Help.html'))
    Get-ChildItem $helpImg -Filter *.png | Where-Object { -not $html.Contains('img/' + $_.Name) } | Remove-Item -Force
}

# empty the folder but keep it, and keep the folders the application writes while it is used (the builds are often started from here)
$keep = @('settings', 'setups', 'data', 'logs', 'images')
if (Test-Path $out) {
    Get-ChildItem $out -Force -File | Remove-Item -Force
    Get-ChildItem $out -Force -Directory | ForEach-Object {
        Get-ChildItem $_.FullName -Force | Where-Object { $keep -notcontains $_.Name.ToLower() } | Remove-Item -Recurse -Force
    }
} else { New-Item -ItemType Directory $out | Out-Null }

$variants = @(
    @{ Rid = 'win-x64'; Arch = 'x64'; Name = 'self-contained';      SelfContained = 'true'  },
    @{ Rid = 'win-x64'; Arch = 'x64'; Name = 'framework-dependent'; SelfContained = 'false' },
    @{ Rid = 'win-x86'; Arch = 'x86'; Name = 'self-contained';      SelfContained = 'true'  },
    @{ Rid = 'win-x86'; Arch = 'x86'; Name = 'framework-dependent'; SelfContained = 'false' }
)
if ($Only) { $variants = @($variants | Where-Object { "$($_.Arch)-$($_.Name)" -eq $Only }); if (-not $variants) { throw "There is no build with the name $Only" } }
$notices = [IO.File]::ReadAllText((Join-Path $root 'THIRD-PARTY-NOTICES.txt'))
$made = @(); $failed = @()
foreach ($v in $variants) {
    $name = "{0}-{1}" -f $v.Arch, $v.Name
    $dir = Join-Path $out $name
    Write-Host "=== $name -> $dir"
    dotnet publish $project -c Release -r $v.Rid --self-contained $v.SelfContained -o $dir `
        -p:DebugType=none -p:DebugSymbols=false -p:PublishReadyToRun=false -nologo -v quiet
    if ($LASTEXITCODE -ne 0) {
        # 'Access denied' on the fresh Cmu200Control.dll (seen with other applications, December 2026): the antivirus program blocks the new file.
        # Look at its notifications and allow the project folder, then run this script again.
        Write-Warning "$name could not be built (see the message above). 'Access denied' on Cmu200Control.dll: blocked by the antivirus program."
        $failed += $name
        if ((Test-Path $dir) -and -not (Get-ChildItem $dir -Recurse -File)) { Remove-Item $dir -Recurse -Force }
        continue
    }
    # a single-file build: nothing but the exe (and the folders the application itself writes)
    $extra = Get-ChildItem $dir -File | Where-Object { $_.Name -ne 'Cmu200Control.exe' }
    if ($extra) { throw "Publishing ${name}: more than the exe in $dir : $($extra.Name -join ', ')" }
    # every library in the exe has its license in THIRD-PARTY-NOTICES.txt, with the right version
    $deps = Get-Content (Join-Path $root "source\Cmu200Control\obj\Release\net10.0-windows\$($v.Rid)\Cmu200Control.deps.json") -Raw | ConvertFrom-Json
    $inside = foreach ($t in $deps.targets.PSObject.Properties) { foreach ($l in $t.Value.PSObject.Properties) { if ($deps.libraries.($l.Name).type -eq 'package' -and ($l.Value.runtime -or $l.Value.native)) { $l.Name -replace '/', ' ' } } }
    $without = $inside | Where-Object { $notices -notmatch ('(?m)^\s+' + [regex]::Escape($_) + '\s') }
    if (-not $inside -or $without) { throw "Publishing ${name}: not in THIRD-PARTY-NOTICES.txt: $($without -join ', ')" }
    $made += $name
}
$about = @{
    'x64-self-contained'      = '64-bit Windows, fully portable: contains the .NET runtime, nothing has to be installed.'
    'x64-framework-dependent' = '64-bit Windows, application only (small). Needs the .NET 10 Desktop Runtime (x64).'
    'x86-self-contained'      = '32-bit, fully portable: contains the .NET runtime, nothing has to be installed.'
    'x86-framework-dependent' = '32-bit, application only (small). Needs the .NET 10 Desktop Runtime (x86).'
}
$list = ($made | ForEach-Object { "{0,-28}{1}" -f $_, $about[$_] }) -join "`r`n"
if ($failed) { $list += "`r`n`r`nNot in this folder, because the build failed: $($failed -join ', ')" }
$readme = @"
CMU 200 Control - spectrum, power, signals and response with the R&S CMU 200 - published builds
================================================================================================

$list

Use the 64-bit version, unless Windows itself is 32-bit, or the GPIB interface only has a 32-bit driver (visa32.dll or gpib-32.dll).

Every build is a single file, Cmu200Control.exe. Copy it to a folder where it may write and start it: settings, curves and logs are stored in
sub-folders next to the exe, so every copy keeps its own settings. The first start takes a few seconds longer:
.NET unpacks the native libraries inside the exe to a temporary folder once.

The GPIB interface needs its own driver, for the Agilent/Keysight 82357B the Keysight IO Libraries Suite. See drivers\README.md.
RS-232 works without a GPIB interface: a null-modem cable with the control lines (see the help) from a COM port to COM 1 of the unit.
The simulator works without a unit.
Help: F1 or the ? button (the help file is inside the exe and opens in the web browser).
Licenses: MIT License, see LICENSE.txt; the libraries have their own licenses, see THIRD-PARTY-NOTICES.txt. Both are also inside the exe (window About).
"@
Set-Content -Path (Join-Path $out 'README.txt') -Value $readme -Encoding UTF8
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $out 'LICENSE.txt'); Copy-Item (Join-Path $root 'THIRD-PARTY-NOTICES.txt') $out
Write-Host "Done: $out"
$made | ForEach-Object { "{0,-28} Cmu200Control.exe {1,8:N1} MB" -f $_, ((Get-Item (Join-Path $out "$_\Cmu200Control.exe")).Length / 1MB) }
if ($failed) { Write-Warning "Not built: $($failed -join ', ')"; exit 1 }
