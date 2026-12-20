# Puts WebKit for Windows into <out>\webkit: Playwright's build of WebKit (the Windows port, WebKit's own MiniBrowser API),
# pinned to one revision so every build of Search ships the same engine. Search loads WebKit2.dll from there.
param([Parameter(Mandatory)][string]$Out, [string]$Revision = '2405', [string]$Version = '27.2')
$ErrorActionPreference = 'Stop'
$zip = Join-Path $env:RUNNER_TEMP "webkit-win64-$Revision.zip"
$hosts = 'https://cdn.playwright.dev', 'https://playwright.download.prss.microsoft.com', 'https://playwright.azureedge.net'
$got = $false
foreach ($h in $hosts) {
  for ($i = 1; $i -le 3 -and -not $got; $i++) {
    try { Invoke-WebRequest "$h/builds/webkit/$Revision/webkit-win64.zip" -OutFile $zip -TimeoutSec 300; $got = $true }
    catch { Write-Host "WebKit from $h failed (try $i): $($_.Exception.Message)"; Start-Sleep -Seconds (5 * $i) }
  }
  if ($got) { break }
}
if (-not $got) { throw 'Could not download WebKit' }
$dest = Join-Path $Out 'webkit'
if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
Expand-Archive $zip $dest
# Playwright's own test browser is not needed: Search hosts WebKit itself.
Remove-Item (Join-Path $dest 'Playwright.exe') -ErrorAction SilentlyContinue
Set-Content (Join-Path $dest 'VERSION') $Version -NoNewline
Copy-Item (Join-Path $PSScriptRoot 'WEBKIT-NOTICE.txt') (Join-Path $dest 'NOTICE.txt')
"WebKit $Version (Playwright build $Revision): " + [math]::Round(((Get-ChildItem $dest -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 1) + ' MB, sha256 ' + (Get-FileHash $zip -Algorithm SHA256).Hash
foreach ($must in 'WebKit2.dll', 'WebKitWebProcess.exe', 'WebKitNetworkProcess.exe') { if (-not (Test-Path (Join-Path $dest $must))) { throw "WebKit is missing $must" } }
