param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $compiler = "$fx\csc.exe"
    if (!(Test-Path $compiler)) { throw 'Cần .NET Framework 4.8 x64.' }
    New-Item -ItemType Directory -Force bin | Out-Null
    function Invoke-Compile([string[]]$options) {
        & $compiler /nologo /codepage:65001 /platform:x64 /warn:4 /langversion:5 @options
        if ($LASTEXITCODE -ne 0) { throw 'Biên dịch thất bại.' }
    }
    $core = (Get-ChildItem src/Domain,src/Application -Recurse -Filter *.cs).FullName
    Invoke-Compile (@('/target:library','/out:bin/Automation.Core.dll') + $core)
    $refs = @('/r:bin/Automation.Core.dll',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll",'/r:System.Xaml.dll','/r:System.Xml.Linq.dll')
    foreach ($dll in @('System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Web.Extensions.dll')) {
        $dllPath = Join-Path $fx $dll
        if (Test-Path $dllPath) { $refs += "/r:$dllPath" }
    }
    $files = (Get-ChildItem src/Infrastructure,src/Presentation,src/Bootstrap -Recurse -Filter *.cs).FullName
    $resources = @('/resource:src/Presentation/Views/WorkflowsView.xaml,WorkflowsView.xaml','/resource:.docs/Bao cao 4/database/schema.sql,schema.sql')
    Invoke-Compile ($refs + $resources + @('/target:winexe','/win32manifest:src/Bootstrap/app.manifest','/out:bin/Automation.exe') + $files)
    if ($Test) {
        Invoke-Compile ($refs + @('/r:bin/Automation.exe','/target:exe','/out:bin/Checks.exe') + (Get-ChildItem tests -Recurse -Filter *.cs).FullName)
        & .\bin\Checks.exe
        if ($LASTEXITCODE -ne 0) { throw 'Kiểm tra thất bại.' }
    }
} finally { Pop-Location }
