$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    dotnet restore OtoNabiz.sln --locked-mode
    if($LASTEXITCODE -ne 0){throw 'Paket doğrulama başarısız.'}
    dotnet test tests/OtoNabiz.Tests --no-restore --logger 'trx;LogFileName=acceptance.trx'
    if($LASTEXITCODE -ne 0){throw 'Testler başarısız.'}
    dotnet publish src/OtoNabiz.Api -c Release -r win-x64 --self-contained false -o artifacts/server
    if($LASTEXITCODE -ne 0){throw 'Sunucu paketi üretilemedi.'}
    dotnet publish src/OtoNabiz.Desktop -c Release -r win-x64 --self-contained false -o artifacts/desktop
    if($LASTEXITCODE -ne 0){throw 'Masaüstü paketi üretilemedi.'}
    dotnet publish src/OtoNabiz.Launcher -c Release -r win-x64 --self-contained false -o artifacts/launcher
    if($LASTEXITCODE -ne 0){throw 'Başlatıcı paketi üretilemedi.'}
}finally{Pop-Location}
