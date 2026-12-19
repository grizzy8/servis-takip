<#
  Kurulum paketini üretir: yayınla (self-contained) -> bağlantı dosyasını yaz -> Inno Setup ile ServisTakip-Kurulum.exe.
  Bağlantı adresi repoda değil, User Secrets'taki 'Neon:BaglantiDizesi' anahtarındadır. Bağlantı dosyası git'in yok saydığı
  artifacts/ klasörüne yazılır; kurulum dosyası varsayılan olarak artifacts\kurulum altına konur.
  Parametre -Genel: bağlantı GÖMÜLMEZ (herkese açık dağıtım için); kurulum sihirbazı bağlantı adresini sorar. Çıktı: <CiktiKlasoru>\genel\ServisTakip-Kurulum-Genel.exe.
  Parametre -CiktiKlasoru: kurulum dosyasının yazılacağı klasör (varsayılan: artifacts\kurulum). Bağlantı gömülü paketi repo dışına koymak için kullanılır.
  Parametre -AiAnahtariniGom: 'Ai:Gemini:ApiKey' da pakete konur (varsayılan kapalı; anahtar paketten okunabilir).
#>
param([switch]$AiAnahtariniGom, [switch]$Genel, [string]$CiktiKlasoru)
$ErrorActionPreference = "Stop"
$depo = Split-Path -Parent $PSScriptRoot
$yayin = Join-Path $depo "artifacts\yayin"
$kok = if ($CiktiKlasoru) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($CiktiKlasoru) } else { Join-Path $depo "artifacts\kurulum" }
$cikti = if ($Genel) { Join-Path $kok "genel" } else { $kok }
$iscc = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if (-not (Test-Path $iscc)) { throw "Inno Setup bulunamadı: $iscc" }

if (Test-Path $yayin) { Remove-Item $yayin -Recurse -Force }
dotnet publish "$depo\src\ServisTakip.UI\ServisTakip.UI.csproj" -c Release -r win-x64 --self-contained true `
  -p:DebugType=none -p:SatelliteResourceLanguages=en -o $yayin
if ($LASTEXITCODE -ne 0) { throw "dotnet publish başarısız" }

if ($Genel) {
  if (Test-Path (Join-Path $yayin "appsettings.local.json")) { throw "Genel pakette bağlantı dosyası olmamalı." }
  Write-Host "Genel paket: bağlantı gömülmez, kurulumda sorulur."
} else {
  function Gizli($anahtar) {
    $satir = (dotnet user-secrets list --project "$depo\src\ServisTakip.UI" 2>$null) | Where-Object { $_ -like "$anahtar*=*" } | Select-Object -First 1
    if (-not $satir) { return $null }
    return ($satir -replace '^[^=]*=\s*', '')
  }
  $baglanti = Gizli "Neon:BaglantiDizesi"
  if (-not $baglanti) { throw "User Secrets'ta Neon:BaglantiDizesi yok." }
  $ayar = @{ ConnectionStrings = @{ ServisTakip = $baglanti } }
  if ($AiAnahtariniGom) {
    $ai = Gizli "Ai:Gemini:ApiKey"
    if ($ai) { $ayar.Ai = @{ Gemini = @{ ApiKey = $ai } } }
  }
  $ayar | ConvertTo-Json -Depth 5 | Set-Content -Path (Join-Path $yayin "appsettings.local.json") -Encoding UTF8
}

New-Item -ItemType Directory -Force $cikti | Out-Null
$isccArgs = @("/DYayinKlasoru=$yayin", "/DCiktiKlasoru=$cikti")
if ($Genel) { $isccArgs += "/DBaglantiSor=1" }
& $iscc @isccArgs "$PSScriptRoot\ServisTakip.iss"
if ($LASTEXITCODE -ne 0) { throw "Inno Setup derlemesi başarısız" }
$ad = if ($Genel) { "ServisTakip-Kurulum-Genel.exe" } else { "ServisTakip-Kurulum.exe" }
Write-Host "Hazır: $cikti\$ad"

