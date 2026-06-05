param(
    [switch]$StopRunningApp
)

$ErrorActionPreference = "Stop"
$workspace = Split-Path -Parent $PSScriptRoot
Set-Location $workspace

if ($StopRunningApp) {
    Get-Process -Name "ManufacturingAiAssistant.App" -ErrorAction SilentlyContinue |
        Stop-Process -Force
}

dotnet build "ManufacturingAiAssistant.sln" --no-restore -m:1 -nr:false -p:UseAppHost=false -v:m
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

dotnet "ManufacturingAiAssistant.Tests\bin\Debug\net8.0-windows10.0.22621.0\ManufacturingAiAssistant.Tests.dll"
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
