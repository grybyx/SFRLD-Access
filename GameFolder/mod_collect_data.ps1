# SFRLD-Access (SkyForceAccess): collects the mod's logs and settings into a ZIP on the desktop.
# The file name contains date and time so older collections are not overwritten.
# Messages follow the Windows display language (German or English).
$ErrorActionPreference = 'SilentlyContinue'
$de = (Get-UICulture).TwoLetterISOLanguageName -eq 'de'
$game = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $game
$desktop = [Environment]::GetFolderPath('Desktop')
$stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm'
$prefix = if ($de) { 'SkyForceAccess_Daten_' } else { 'SkyForceAccess_Data_' }
$target = Join-Path $desktop ($prefix + $stamp + '.zip')
$tmp = Join-Path $env:TEMP ('SkyForceAccess_Data_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp | Out-Null
$files = @(
  'BepInEx\LogOutput.log',
  'BepInEx\config\BepInEx.cfg',
  'BepInEx\plugins\SkyForceAccess\SkyForceAccess.log',
  'BepInEx\plugins\SkyForceAccess\SkyForceAccess_vorher.log',
  'BepInEx\plugins\SkyForceAccess\SkyForceAccessSpeech.log',
  'BepInEx\plugins\SkyForceAccess\SkyForceAccess.cfg',
  'BepInEx\plugins\SkyForceAccess\SkyForceAccess_szenenbild.log',
  'BepInEx\plugins\SkyForceAccess\build_log.txt',
  'BepInEx\plugins\SkyForceAccess\Bauprotokoll.txt'
)
foreach ($f in $files) {
  if (Test-Path $f) { Copy-Item $f -Destination (Join-Path $tmp (Split-Path $f -Leaf)) }
}
# Scene description: log and state of the folder shared by all mods (no models, no pictures)
$ai = Join-Path $env:LOCALAPPDATA 'Grybyx\SceneAI'
$loc = Join-Path $ai 'location.txt'
if (Test-Path $loc) { $ai = (Get-Content $loc -Encoding UTF8 | Select-Object -First 1).Trim() }
foreach ($n in 'SceneAI.log', 'manifest.json', 'accepted.json') {
  $f = Join-Path $ai $n
  if (Test-Path $f) { Copy-Item $f -Destination (Join-Path $tmp ('SceneAI_' + $n)) }
}
Get-ChildItem -Directory -Filter '*_Data' | ForEach-Object {
  $o = Join-Path $_.FullName 'output_log.txt'
  if (Test-Path $o) { Copy-Item $o -Destination (Join-Path $tmp 'output_log.txt') }
}
# Crash reports: Unity puts them into the game folder (folder named by date) or under %TEMP%,
# Windows under WER. Only the three newest, without large memory dumps.
$crashes = Join-Path $tmp 'Crashes'
New-Item -ItemType Directory -Path $crashes | Out-Null
$sources = @()
$sources += Get-ChildItem -Directory | Where-Object { $_.Name -match '^\d{4}-\d{2}-\d{2}_\d{6}$' }
$sources += Get-ChildItem -Directory -Path (Join-Path $env:TEMP '*\Sky Force*\Crashes\*')
$sources += Get-ChildItem -Directory -Path (Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\WER\ReportArchive') | Where-Object { $_.Name -like '*SkyForce*' -or $_.Name -like '*Sky Force*' }
$sources | Sort-Object LastWriteTime -Descending | Select-Object -First 3 | ForEach-Object {
  $z = Join-Path $crashes $_.Name
  New-Item -ItemType Directory -Path $z | Out-Null
  Get-ChildItem -File -Path $_.FullName | Where-Object { $_.Length -lt 5MB } | ForEach-Object { Copy-Item $_.FullName -Destination $z }
}
if (-not (Get-ChildItem -Path $crashes)) { Remove-Item $crashes -Recurse -Force }
if (Test-Path $target) { Remove-Item $target -Force }
Compress-Archive -Path (Join-Path $tmp '*') -DestinationPath $target -Force
Remove-Item $tmp -Recurse -Force
$v = New-Object -ComObject SAPI.SpVoice
if (Test-Path $target) {
  if ($de) { [void]$v.Speak('Die Datei Sky Force Access Daten mit Datum und Uhrzeit liegt jetzt auf dem Desktop.') }
  else { [void]$v.Speak('The file Sky Force Access Data with date and time is now on your desktop.') }
} else {
  if ($de) { [void]$v.Speak('Es konnten keine Daten gesammelt werden.') }
  else { [void]$v.Speak('No data could be collected.') }
}
