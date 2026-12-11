[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Hosted', 'Plugin', 'Browser', 'Docker')]
    [string]$CheDo
)
$ErrorActionPreference = 'Stop'
function Invoke-Checked([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Lỗi khi chạy $Program (mã $LASTEXITCODE)." }
}
switch ($CheDo) {
    'Hosted' { Invoke-Checked codex @('mcp','add','drawio-hosted','--url','https://mcp.draw.io/mcp') }
    'Plugin' {
        Invoke-Checked codex @('plugin','marketplace','add','jgraph/drawio-mcp')
        Invoke-Checked codex @('plugin','add','drawio@drawio')
    }
    'Browser' { Invoke-Checked codex @('mcp','add','drawio-browser','--','npx.cmd','-y','@drawio/mcp') }
    'Docker' {
        Invoke-Checked docker @('compose','-f', (Join-Path $PSScriptRoot 'compose.yaml'),'up','-d')
        Invoke-Checked codex @('mcp','add','drawio-local','--url','http://127.0.0.1:3001/mcp')
    }
}
