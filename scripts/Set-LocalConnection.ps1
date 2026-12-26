param([string]$SqlServer='(localdb)\MSSQLLocalDB',[string]$Database='OtoNabizDemo')
# Bağlantı dizesini Git dışındaki appsettings.local.json dosyasına yazar. Var olan bağlantıya ve diğer ayarlara dokunmaz.
$ErrorActionPreference='Stop'
if($env:ConnectionStrings__OtoNabiz){return}
$path=Join-Path (Split-Path -Parent $PSScriptRoot) 'src/OtoNabiz.Api/appsettings.local.json'
$settings=if(Test-Path -LiteralPath $path){Get-Content -LiteralPath $path -Raw -Encoding UTF8|ConvertFrom-Json}else{[pscustomobject]@{}}
if($settings.ConnectionStrings.OtoNabiz){return}
$builder=New-Object System.Data.Common.DbConnectionStringBuilder
$builder['Data Source']=$SqlServer
$builder['Initial Catalog']=$Database
$builder['Integrated Security']='true'
$builder['TrustServerCertificate']='true'
$settings|Add-Member -NotePropertyName ConnectionStrings -NotePropertyValue ([pscustomobject]@{OtoNabiz=$builder.get_ConnectionString()}) -Force
[IO.File]::WriteAllText($path,($settings|ConvertTo-Json -Depth 10))
Write-Host 'Bağlantı ayarı appsettings.local.json dosyasına yazıldı.'
