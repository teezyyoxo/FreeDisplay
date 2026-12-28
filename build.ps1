# Build the portable Windows app using the .NET Framework tools included in Windows.
[CmdletBinding()]
param([switch] $Test, [switch] $Probe)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$output = Join-Path $PSScriptRoot 'build\windows'
$release = Join-Path $PSScriptRoot 'apps\Windows'
New-Item -ItemType Directory -Force -Path $output, $release | Out-Null

# Package the original macOS art at native resolutions as a PNG-backed ICO.
$icon = Join-Path $output 'FreeDisplay.ico'
$assets = Join-Path $PSScriptRoot 'FreeDisplay\Assets.xcassets\AppIcon.appiconset'
$sizes = @(16, 32, 64, 128, 256)
$writer = [IO.BinaryWriter]::new([IO.File]::Create($icon))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $length = (Get-Item -LiteralPath "$assets\icon_$size.png").Length
        $writer.Write([byte]($size % 256))
        $writer.Write([byte]($size % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$length)
        $writer.Write([int]$offset)
        $offset += $length
    }
    foreach ($size in $sizes) { $writer.Write([IO.File]::ReadAllBytes("$assets\icon_$size.png")) }
} finally { $writer.Dispose() }

Push-Location -LiteralPath $PSScriptRoot
try {
    $common = @('/nologo', '/warnaserror+', '/optimize+', '/platform:x64', '/codepage:65001',
        '/win32manifest:Windows\FreeDisplay.manifest', "/win32icon:$icon", "/resource:$icon,FreeDisplay.ico",
        "/lib:$framework\WPF", '/r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll',
        '/r:System.Windows.Forms.dll,System.Drawing.dll')
    foreach ($view in Get-ChildItem -LiteralPath Windows -Filter '*.xaml') {
        $common += "/resource:$($view.FullName),$($view.Name)"
    }
    $sources = @(Get-ChildItem -LiteralPath Windows -Filter '*.cs' | ForEach-Object { $_.FullName })
    if ($Test) {
        & $compiler @common /target:exe "/out:$output\Tests.exe" /main:FreeDisplay.Tests @sources tests\WindowsTests.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & "$output\Tests.exe"
        if ($LASTEXITCODE) { throw 'Windows tests failed' }
    }
    if ($Probe) {
        & $compiler @common /target:exe "/out:$output\Probe.exe" /main:FreeDisplay.MonitorProbe @sources tests\WindowsMonitorProbe.cs
        if ($LASTEXITCODE) { throw 'Probe compilation failed' }
        & "$output\Probe.exe"
        if ($LASTEXITCODE) { throw 'Monitor probe failed' }
    }
    $exe = Join-Path $release 'FreeDisplay.exe'
    & $compiler @common /target:winexe "/out:$exe" @sources
    if ($LASTEXITCODE) { throw 'Build failed. Quit FreeDisplay before rebuilding.' }
    $version = (Get-Item -LiteralPath $exe).VersionInfo.ProductVersion
    $zip = Join-Path $output "FreeDisplay-Windows-$version-x64.zip"
    Compress-Archive -LiteralPath $exe,"$PSScriptRoot\Windows\README.md","$PSScriptRoot\Windows\LICENSE.txt" -DestinationPath $zip -Force
    $sha = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$sha  $([IO.Path]::GetFileName($zip))" | Set-Content -Encoding Ascii -LiteralPath "$zip.sha256"
    Write-Output "App  $exe" "ZIP  $zip" "SHA256  $sha"
} finally { Pop-Location }
