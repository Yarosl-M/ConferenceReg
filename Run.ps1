# PowerShell 7
param([switch]$Check)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$local = Join-Path $PSScriptRoot '../.dotnet10'
if (Test-Path "$local/dotnet.exe") {
    $env:DOTNET_ROOT = (Resolve-Path $local).Path
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    $env:DOTNET_CLI_HOME = (Resolve-Path ..).Path
    $env:NUGET_PACKAGES = Join-Path $env:DOTNET_CLI_HOME '.packages'
}
dotnet build ConferenceReg.slnx --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
if ($Check) {
    & "$PSScriptRoot/tests/Registration.ps1"
    return
}

$api = Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList 'run --no-build --project ConferenceReg.Api --launch-profile http' -WindowStyle Hidden -PassThru
try {
    for ($i = 0; $i -lt 80; $i++) {
        if ($api.HasExited) { throw 'API stopped. Check port 5080 or run the API separately.' }
        try {
            $null = Invoke-RestMethod 'http://localhost:5080/api/sections' -TimeoutSec 1
            break
        } catch { Start-Sleep -Milliseconds 250 }
    }
    if ($i -eq 80) { throw 'API timeout' }
    Write-Host 'ConferenceReg: http://localhost:5121'
    dotnet run --no-build --project ConferenceReg.App --launch-profile http
}
finally {
    if (!$api.HasExited) { $api.Kill($true); $api.WaitForExit() }
}
