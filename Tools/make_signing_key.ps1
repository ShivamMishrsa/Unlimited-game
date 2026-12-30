# Makes the key that signs the game for Google Play. Run it once, and keep the folder safe.
# Nothing from that folder may ever go into the repo.
param([string]$Folder = 'C:\dev\slidventure-private')
$ErrorActionPreference = 'Stop'
$key = Join-Path $Folder 'upload.keystore'
$config = Join-Path $Folder 'release.json'
if (Test-Path $key) { Write-Host "There is already a key: $key. It was not changed."; exit 1 }

$keytool = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe' | Select-Object -Last 1
if (-not $keytool) { Write-Host 'keytool.exe was not found. Is Unity installed with Android support?'; exit 1 }

function Read-Password($text) {
    $secure = Read-Host $text -AsSecureString
    (New-Object System.Net.NetworkCredential('', $secure)).Password
}
$first = Read-Password 'New password (at least 8 letters or numbers)'
if ($first.Length -lt 8) { Write-Host 'Too short. Nothing was made.'; exit 1 }
if ($first -cne (Read-Password 'The same password again')) { Write-Host 'They are not the same. Nothing was made.'; exit 1 }

New-Item -ItemType Directory -Force $Folder | Out-Null
$env:SLID_KEY_PASS = $first
try {
    & $keytool.FullName -genkeypair -keystore $key -storetype PKCS12 -alias upload -keyalg RSA -keysize 4096 -validity 10000 `
        -dname 'CN=Game upload key' '-storepass:env' SLID_KEY_PASS '-keypass:env' SLID_KEY_PASS
    if ($LASTEXITCODE -ne 0) { throw 'keytool failed' }
} finally { Remove-Item Env:SLID_KEY_PASS }

$settings = [ordered]@{ keystore = $key; keyAlias = 'upload'; password = $first; versionCode = 1; liveAds = $false; admobAppId = ''; rewardUnit = ''; fullUnit = ''; policyAddress = '' }
[IO.File]::WriteAllText($config, ($settings | ConvertTo-Json))
Write-Host "Done. Copy the whole folder $Folder to a USB stick or another safe place, and write the password on paper."
