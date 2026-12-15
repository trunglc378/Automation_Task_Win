param(
    [string]$OutputDir = "dist\SATW-2.0-win-x64"
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & .\build.ps1 -Test
    if ($LASTEXITCODE -ne 0) { throw "Build hoặc kiểm thử thất bại." }

    $target = Join-Path $root $OutputDir
    if (Test-Path $target) { Remove-Item -Recurse -Force $target }
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $target "database") | Out-Null

    Copy-Item "bin\Automation.exe" $target
    Copy-Item "bin\Automation.Core.dll" $target
    Copy-Item ".docs\Bao cao 4\database\schema.sql" (Join-Path $target "database")
    Copy-Item ".docs\Bao cao 4\database\upgrade-v2.sql" (Join-Path $target "database")

    $sums = @()
    Get-ChildItem -Path $target -Recurse -File | Sort-Object FullName | ForEach-Object {
        $hash = (Get-FileHash -Path $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $rel = $_.FullName.Substring($target.Length).TrimStart('\')
        $sums += "$hash  $rel"
    }
    Set-Content -Path (Join-Path $target "SHA256SUMS.txt") -Value $sums -Encoding UTF8
    Write-Host "Dong goi offline thanh cong tai: $target"
} finally {
    Pop-Location
}
