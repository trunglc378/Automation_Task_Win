param([switch]$Test, [ValidateSet("bin","bin/Replay","bin/Recovery","bin/Flexible","bin/Tabs","bin/Desktop","bin/Desktop2","bin/Desktop22","bin/Desktop221","bin/Desktop222","bin/Desktop223")][string]$OutputDir="bin")
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $compiler = "$fx\csc.exe"
    if (!(Test-Path $compiler)) { throw 'Cần .NET Framework 4.8 x64.' }
    New-Item -ItemType Directory -Force $OutputDir | Out-Null
    function Invoke-Compile([string[]]$options) {
        & $compiler /nologo /codepage:65001 /platform:x64 /warn:4 /langversion:5 @options
        if ($LASTEXITCODE -ne 0) { throw 'Biên dịch thất bại.' }
    }
    $core = (Get-ChildItem src/Domain,src/Application -Recurse -Filter *.cs).FullName
    Invoke-Compile (@('/target:library',"/out:$OutputDir/Automation.Core.dll") + $core)
    $refs = @("/r:$OutputDir/Automation.Core.dll","/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll",'/r:System.Xaml.dll','/r:System.Xml.Linq.dll')
    $refs += @("/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll")
    foreach ($dll in @('System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Web.Extensions.dll')) {
        $dllPath = Join-Path $fx $dll
        if (Test-Path $dllPath) { $refs += "/r:$dllPath" }
    }
    $files = (Get-ChildItem src/Infrastructure,src/Presentation,src/Bootstrap -Recurse -Filter *.cs).FullName
    $resources = @('/resource:src/Presentation/Views/WorkflowsView.xaml,WorkflowsView.xaml','/resource:.docs/Bao cao 4/database/schema.sql,schema.sql')
    Invoke-Compile ($refs + $resources + @('/target:winexe','/win32manifest:src/Bootstrap/app.manifest',"/out:$OutputDir/Automation.exe") + $files)
    if ($Test) {
        Invoke-Compile ($refs + @("/r:$OutputDir/Automation.exe",'/target:exe',"/out:$OutputDir/Checks.exe") + (Get-ChildItem tests -Recurse -Filter *.cs).FullName)
        & (Join-Path $OutputDir "Checks.exe")
        if ($LASTEXITCODE -ne 0) { throw 'Kiểm tra thất bại.' }
    }
} finally { Pop-Location }
