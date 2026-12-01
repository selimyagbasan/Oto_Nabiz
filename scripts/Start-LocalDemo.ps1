param([switch]$SeedDemo,[switch]$DemoAdmin)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    dotnet restore OtoNabiz.sln
    if($LASTEXITCODE -ne 0){throw 'Paketler yüklenemedi. DevExpress paket kaynağını kontrol edin.'}
    dotnet build OtoNabiz.sln --no-restore
    if($LASTEXITCODE -ne 0){throw 'Derleme başarısız.'}
    dotnet dev-certs https --trust
    if($LASTEXITCODE -ne 0){throw 'Yerel geliştirme sertifikası hazırlanamadı.'}
    $env:ConnectionStrings__OtoNabiz='Server=(localdb)\MSSQLLocalDB;Database=OtoNabizDemo;Integrated Security=true;TrustServerCertificate=true'
    $env:Bootstrap__UserName='yonetici'
    $password=Read-Host 'İlk kurulum yönetici parolası (en az 10 karakter, büyük/küçük harf, rakam, simge)' -AsSecureString
    $ptr=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($password)
    try{$env:Bootstrap__Password=[Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)}
    $arguments=@('run','--project','src/OtoNabiz.Api','--no-build','--no-launch-profile','--','--initialize')
    if($SeedDemo){$arguments+='--seed-demo'}
    if($DemoAdmin){$arguments+='--demo-admin'}
    & dotnet @arguments
    if($LASTEXITCODE -ne 0){throw 'Veritabanı kurulamadı.'}
    Remove-Item Env:Bootstrap__Password -ErrorAction SilentlyContinue
    Write-Host 'Sunucu https://localhost:7243 adresinde çalışacak. Başka bir terminalde scripts/Start-Desktop.ps1 çalıştırın.'
    $env:ASPNETCORE_URLS='https://localhost:7243'
    dotnet run --project src/OtoNabiz.Api --no-build --no-launch-profile
} finally {Remove-Item Env:Bootstrap__Password -ErrorAction SilentlyContinue;Pop-Location}
