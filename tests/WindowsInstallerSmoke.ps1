param([string]$Compiler, [string]$OutputFolder)
$ErrorActionPreference = 'Stop'
$test = Join-Path $OutputFolder ('update-test-' + [guid]::NewGuid().ToString('N'))
foreach ($scenario in 'success','rollback') {
    $root = Join-Path $test $scenario
    $candidate = Join-Path $root 'candidate'
    New-Item -ItemType Directory -Path $candidate | Out-Null
    $common = '/nologo','/warnaserror+','/platform:x64','/target:exe','Windows\UpdateInstall.cs','tests\WindowsInstallerSmoke.cs'
    & $Compiler "/out:$root\FreeDisplay.exe" @common
    if ($LASTEXITCODE) { throw 'Installer test compilation failed' }
    & $Compiler /define:CANDIDATE "/out:$candidate\FreeDisplay.exe" @common
    if ($LASTEXITCODE) { throw 'Update candidate compilation failed' }
    $expected = '0.2.0-preview.10'
    if ($scenario -eq 'rollback') {
        New-Item -ItemType File -Path "$root\fail.txt" | Out-Null
        $expected = '0.2.0-preview.9'
    }
    & "$root\FreeDisplay.exe"
    if ($LASTEXITCODE) { throw "Installer test failed ($scenario)" }
    for ($i=0; $i -lt 100 -and !(Test-Path -LiteralPath "$root\started.txt"); $i++) {
        Start-Sleep -Milliseconds 100
    }
    if ((Get-Content -LiteralPath "$root\started.txt" -Raw) -ne $expected -or
        (Get-Item -LiteralPath "$root\FreeDisplay.exe").VersionInfo.ProductVersion -ne $expected) {
        throw "Unexpected app launched after $scenario"
    }
    Write-Output "PASS same-path installer $scenario ($expected)"
}
