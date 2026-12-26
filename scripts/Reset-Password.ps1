param([string]$UserName='yonetici')
# Unutulan parolayı yeniler. Parola ekranda görünmez, dosyaya veya komut geçmişine yazılmaz.
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    dotnet build src/OtoNabiz.Api
    if($LASTEXITCODE -ne 0){throw 'Derleme başarısız.'}
    $password=Read-Host "$UserName için yeni parola (en az 10 karakter, büyük/küçük harf, rakam, simge)" -AsSecureString
    $repeat=Read-Host 'Yeni parola (tekrar)' -AsSecureString
    $plain=[Net.NetworkCredential]::new('',$password).Password
    if($plain -cne [Net.NetworkCredential]::new('',$repeat).Password){throw 'Parolalar aynı değil. Hiçbir şey değiştirilmedi.'}
    $env:Bootstrap__UserName=$UserName
    $env:Bootstrap__Password=$plain
    dotnet run --project src/OtoNabiz.Api --no-build --no-launch-profile -- --reset-password
    if($LASTEXITCODE -ne 0){throw 'Parola yenilenemedi. Yukarıdaki hata iletisine bakın.'}
} finally {
    Remove-Item Env:Bootstrap__Password,Env:Bootstrap__UserName -ErrorAction SilentlyContinue
    Pop-Location
}
