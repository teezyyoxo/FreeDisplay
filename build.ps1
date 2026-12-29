# Build the portable Windows app using the .NET Framework tools included in Windows.
[CmdletBinding()]
param([switch] $Test, [switch] $Probe, [switch] $LocalPreview)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$output = Join-Path $PSScriptRoot 'build\windows'
$release = Join-Path $PSScriptRoot 'apps\Windows'
New-Item -ItemType Directory -Force -Path $output, $release | Out-Null

# .NET Framework's Icon.ToBitmap reads small PNG-backed frames as raw pixels.
# Use 32-bit DIBs for the tray and menus, keeping larger shell frames compressed.
Add-Type -AssemblyName System.Drawing
function Get-FreeDisplayIconFrame([string]$path, [int]$size) {
    if ($size -gt 64) { return ,([IO.File]::ReadAllBytes($path)) }
    $bitmap = [Drawing.Bitmap]::new($path)
    $memory = [IO.MemoryStream]::new()
    $frame = [IO.BinaryWriter]::new($memory)
    try {
        $frame.Write([int]40)
        $frame.Write($size)
        $frame.Write([int](2 * $size)) # Height includes the AND mask.
        $frame.Write([uint16]1)
        $frame.Write([uint16]32)
        $frame.Write([byte[]]::new(24))
        for ($y = $size - 1; $y -ge 0; $y--) {
            for ($x = 0; $x -lt $size; $x++) {
                $frame.Write($bitmap.GetPixel($x, $y).ToArgb())
            }
        }
        $frame.Write([byte[]]::new(4 * [Math]::Ceiling($size / 32) * $size))
        return ,($memory.ToArray())
    } finally {
        $frame.Dispose()
        $bitmap.Dispose()
    }
}

$icon = Join-Path $output 'FreeDisplay.ico'
$assets = Join-Path $PSScriptRoot 'FreeDisplay\Assets.xcassets\AppIcon.appiconset'
$sizes = @(16, 32, 64, 128, 256)
$frames = @{}
foreach ($size in $sizes) {
    $frames[$size] = Get-FreeDisplayIconFrame "$assets\icon_$size.png" $size
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create($icon))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $length = $frames[$size].Length
        $writer.Write([byte]($size % 256))
        $writer.Write([byte]($size % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$length)
        $writer.Write([int]$offset)
        $offset += $length
    }
    foreach ($size in $sizes) { $writer.Write($frames[$size]) }
} finally { $writer.Dispose() }

Push-Location -LiteralPath $PSScriptRoot
try {
    # Give each compilation a short, readable ID. Trial builds stay under build/.
    $alphabet = 'abcdefghjklmnpqrstuvwxyz23456789'
    do {
        $buildId = -join ([guid]::NewGuid().ToByteArray()[0..7] | ForEach-Object { $alphabet[$_ -band 31] })
    } until ($buildId -cmatch '[a-z]' -and $buildId -match '[2-9]')
    $buildIdFile = Join-Path $output 'BuildId.txt'
    Set-Content -LiteralPath $buildIdFile -Value $buildId -Encoding Ascii -NoNewline
    $common = @('/nologo', '/warnaserror+', '/optimize+', '/platform:x64', '/codepage:65001',
        "/resource:$buildIdFile,BuildId.txt",
        '/r:System.Runtime.Serialization.dll,System.IO.Compression.dll',
        '/win32manifest:Windows\FreeDisplay.manifest', "/win32icon:$icon", "/resource:$icon,FreeDisplay.ico",
        "/lib:$framework\WPF", '/r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll',
        '/r:System.Windows.Forms.dll,System.Drawing.dll,UIAutomationClient.dll,UIAutomationTypes.dll')
    if ($LocalPreview) { $common += '/define:LOCAL_PREVIEW' }
    foreach ($view in Get-ChildItem -LiteralPath Windows -Filter '*.xaml') {
        $common += "/resource:$($view.FullName),$($view.Name)"
    }
    $sources = @(Get-ChildItem -LiteralPath Windows -Filter '*.cs' | ForEach-Object { $_.FullName })
    if ($Test) {
        & $compiler @common /target:exe "/out:$output\Tests.exe" /main:FreeDisplay.Tests @sources tests\WindowsTests.cs tests\WindowsUpdateTests.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & "$output\Tests.exe"
        if ($LASTEXITCODE) { throw 'Windows tests failed' }
        & .\tests\WindowsInstallerSmoke.ps1 -Compiler $compiler -OutputFolder $output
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
    Write-Output "App  $exe" "Build  $buildId" "ZIP  $zip" "SHA256  $sha"
} finally { Pop-Location }
