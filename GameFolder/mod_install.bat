@echo off
setlocal EnableExtensions
rem ---------------------------------------------------------------
rem  SFRLD-Access (SkyForceAccess) - finishes the installation.
rem  The mod comes ready to use; this script removes files of older
rem  versions and checks that everything is in place.
rem  Must be in the Sky Force Reloaded game folder. Run after every update.
rem  Messages follow the Windows display language (German or English).
rem ---------------------------------------------------------------
cd /d "%~dp0"
set "GAME=%~dp0"
set "PLUG=%GAME%BepInEx\plugins\SkyForceAccess"
call :lang

if "%DE%"=="1" (
  set "M_OK=Der Mod ist installiert. Du kannst Sky Force Reloaded jetzt starten."
  set "S_OK=Der Mod ist installiert. Du kannst Sky Force jetzt starten."
  set "M_MISSING=FEHLER: Dateien fehlen. Bitte alles aus dem Ordner GameFolder der ZIP in den Spielordner kopieren."
  set "S_MISSING=Fehler. Es fehlen Dateien des Mods. Bitte alles aus dem Ordner Game Folder der ZIP-Datei in den Spielordner von Sky Force kopieren."
  set "M_NOGAME=FEHLER: Spieldaten nicht gefunden. mod_install.bat muss direkt im Spielordner von Sky Force liegen."
  set "S_NOGAME=Fehler. Die Spieldaten wurden nicht gefunden. Die Datei mod install muss direkt im Spielordner von Sky Force liegen."
) else (
  set "M_OK=The mod is installed. You can start Sky Force Reloaded now."
  set "S_OK=The mod is installed. You can start Sky Force now."
  set "M_MISSING=ERROR: files are missing. Please copy everything from the GameFolder folder of the ZIP into the game folder."
  set "S_MISSING=Error. Files of the mod are missing. Please copy everything from the Game Folder folder of the ZIP file into the Sky Force game folder."
  set "M_NOGAME=ERROR: game data not found. mod_install.bat must be directly in the Sky Force game folder."
  set "S_NOGAME=Error. The game data was not found. The file mod install must be directly in the Sky Force game folder."
)

set "FOUND="
for /d %%D in ("%GAME%*_Data") do if exist "%%~fD\Managed\Assembly-CSharp.dll" set "FOUND=1"
if not defined FOUND goto nogame

rem Files of older versions that this version replaces
if exist "%PLUG%\Mod_bauen.bat" del /q "%PLUG%\Mod_bauen.bat" >nul 2>&1
if exist "%PLUG%\Bauprotokoll.txt" del /q "%PLUG%\Bauprotokoll.txt" >nul 2>&1
if exist "%PLUG%\build_log.txt" del /q "%PLUG%\build_log.txt" >nul 2>&1
if exist "%PLUG%\Quellcode" rd /s /q "%PLUG%\Quellcode" >nul 2>&1
if exist "%PLUG%\src" rd /s /q "%PLUG%\src" >nul 2>&1
if exist "%PLUG%\SkyForceAccess_LIESMICH.txt" del /q "%PLUG%\SkyForceAccess_LIESMICH.txt" >nul 2>&1
if exist "%PLUG%\LIESMICH.txt" del /q "%PLUG%\LIESMICH.txt" >nul 2>&1
if exist "%PLUG%\README.txt" del /q "%PLUG%\README.txt" >nul 2>&1
if exist "%GAME%SkyForceAccess_Daten_sammeln.bat" del /q "%GAME%SkyForceAccess_Daten_sammeln.bat" >nul 2>&1
if exist "%GAME%SkyForceAccess_Daten_sammeln.ps1" del /q "%GAME%SkyForceAccess_Daten_sammeln.ps1" >nul 2>&1

for %%F in ("%GAME%winhttp.dll" "%GAME%BepInEx\core\BepInEx.dll" "%PLUG%\SkyForceAccess.dll" "%PLUG%\SkyForceAccessSpeech.exe" "%PLUG%\SkyForceAccessScene.exe" "%PLUG%\catalog.json") do if not exist %%F goto missing

rem Files downloaded from the internet carry a Windows block marker; remove it from the mod files
powershell -NoProfile -Command "Get-ChildItem -LiteralPath '%PLUG%','%GAME%BepInEx\core' -File | Unblock-File; Unblock-File -LiteralPath '%GAME%winhttp.dll'" >nul 2>&1

echo %M_OK%
call :say "%S_OK%"
timeout /t 5 >nul
exit /b 0

:missing
echo %M_MISSING%
call :say "%S_MISSING%"
pause
exit /b 1

:nogame
echo %M_NOGAME%
call :say "%S_NOGAME%"
pause
exit /b 1

:lang
rem DE=1 if the Windows display language is German
set "DE=0"
for /f "usebackq delims=" %%L in (`powershell -NoProfile -Command "(Get-UICulture).TwoLetterISOLanguageName"`) do if /i "%%L"=="de" set "DE=1"
exit /b 0

:say
powershell -NoProfile -Command "(New-Object -ComObject SAPI.SpVoice).Speak('%~1') | Out-Null" >nul 2>&1
exit /b 0
