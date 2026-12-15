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
    $issPath = Join-Path $root "tools\SATW-Setup.iss"
    if (Test-Path $issPath) {
        Copy-Item $issPath $target
    }

    $sums = @()
    Get-ChildItem -Path $target -Recurse -File | Sort-Object FullName | ForEach-Object {
        $hash = (Get-FileHash -Path $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $rel = $_.FullName.Substring($target.Length).TrimStart('\')
        $sums += "$hash  $rel"
    }
    Set-Content -Path (Join-Path $target "SHA256SUMS.txt") -Value $sums -Encoding UTF8
    Write-Host "Dong goi offline thanh cong tai: $target"

    $isccCmd = Get-Command iscc -ErrorAction SilentlyContinue
    $isccPath = $null
    if ($isccCmd) {
        $isccPath = $isccCmd.Source
    } else {
        $candidates = @(
            "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
            "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
        )
        foreach ($candidate in $candidates) {
            if (Test-Path $candidate) { $isccPath = $candidate; break }
        }
    }

    if ($isccPath -and (Test-Path $issPath)) {
        $installerOut = Join-Path $root "dist\installer"
        New-Item -ItemType Directory -Force -Path $installerOut | Out-Null
        & $isccPath "/DSourceDir=$target" "/O$installerOut" $issPath
        if ($LASTEXITCODE -ne 0) { throw "Bien dich bo cai dat Inno Setup that bai." }
        Write-Host "Da tao bo cai dat Inno Setup tai: $installerOut"
    } else {
        Write-Host "Khong tim thay iscc (Inno Setup) tren may. Da sao chep SATW-Setup.iss vao goi offline; hoan tat goi offline di dong."
    }
} finally {
    Pop-Location
}
