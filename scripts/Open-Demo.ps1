$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$serverExe=Join-Path $projectRoot 'artifacts/server/OtoNabiz.Api.exe'
$desktopExe=Join-Path $projectRoot 'artifacts/desktop/OtoNabiz.Desktop.exe'
if(!(Test-Path -LiteralPath $serverExe) -or !(Test-Path -LiteralPath $desktopExe)){throw 'Önce scripts/Publish.ps1 ile uygulama paketlerini oluşturun.'}
$ready=$false
try{$health=Invoke-RestMethod -Uri 'https://localhost:7243/health';$ready=$health.application -eq 'OtoNabız'}catch{}
if(!$ready){
    $env:ConnectionStrings__OtoNabiz='Server=(localdb)\MSSQLLocalDB;Database=OtoNabizDemo;Integrated Security=true;TrustServerCertificate=true'
    $env:ASPNETCORE_URLS='https://localhost:7243'
    $logs=Join-Path $projectRoot 'artifacts/logs'
    New-Item -ItemType Directory -Path $logs -Force|Out-Null
    Start-Process -FilePath $serverExe -WorkingDirectory (Split-Path $serverExe) -WindowStyle Hidden -RedirectStandardOutput (Join-Path $logs 'server.log') -RedirectStandardError (Join-Path $logs 'server-error.log')|Out-Null
    for($i=0;$i -lt 20;$i++){try{$health=Invoke-RestMethod -Uri 'https://localhost:7243/health';$ready=$health.application -eq 'OtoNabız';if($ready){break}}catch{};Start-Sleep -Milliseconds 500}
    if(!$ready){throw 'Sunucu açılamadı. artifacts/logs klasörünü kontrol edin.'}
}
$env:OTONABIZ_SERVER='https://localhost:7243'
Start-Process -FilePath $desktopExe -WorkingDirectory (Split-Path $desktopExe)
