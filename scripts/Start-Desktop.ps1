param([string]$Server='https://localhost:7243')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$env:OTONABIZ_SERVER=$Server
dotnet run --project (Join-Path $projectRoot 'src/OtoNabiz.Desktop') --no-restore --no-launch-profile
