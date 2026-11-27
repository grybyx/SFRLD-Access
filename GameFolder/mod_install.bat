@echo off
setlocal EnableExtensions
rem ---------------------------------------------------------------
rem  SFRLD-Access (SkyForceAccess) - installs/builds the mod.
rem  Must be in the Sky Force Reloaded game folder. Run after every update.
rem  Uses the C# compiler that ships with Windows (.NET Framework 4).
rem  Messages follow the Windows display language (German or English).
rem ---------------------------------------------------------------
cd /d "%~dp0"
set "GAME=%~dp0"
set "PLUG=%GAME%BepInEx\plugins\SkyForceAccess"
set "CORE=%GAME%BepInEx\core"
call :lang

if "%DE%"=="1" (
  set "M_START=Sky Force Zugaenglichkeits-Mod wird installiert, bitte warten ..."
  set "M_OK=Erfolgreich installiert. Du kannst Sky Force Reloaded jetzt starten."
  set "S_OK=Der Mod wurde erfolgreich installiert. Du kannst Sky Force jetzt starten."
  set "M_FAIL=FEHLER beim Bauen. Details: BepInEx\plugins\SkyForceAccess\build_log.txt. Falls Sky Force laeuft: Spiel beenden und noch einmal starten."
  set "S_FAIL=Fehler beim Installieren. Falls Sky Force noch offen ist, bitte das Spiel beenden und es noch einmal versuchen. Sonst bitte die Datei build log schicken. Sie liegt im Ordner Bep in Ex, plugins, Sky Force Access."
  set "M_NOPLUG=FEHLER: BepInEx\plugins\SkyForceAccess\src fehlt. Bitte den Inhalt des Ordners GameFolder aus der ZIP in den Spielordner kopieren."
  set "S_NOPLUG=Fehler. Der Mod wurde nicht gefunden. Bitte alles aus dem Ordner Game Folder der ZIP-Datei in den Spielordner von Sky Force kopieren."
  set "M_NOCSC=FEHLER: .NET Framework 4 fehlt."
  set "S_NOCSC=Fehler. Das Dot Net Framework 4 wurde nicht gefunden."
  set "M_NOGAME=FEHLER: Spieldaten nicht gefunden. mod_install.bat muss direkt im Spielordner von Sky Force liegen."
  set "S_NOGAME=Fehler. Die Spieldaten wurden nicht gefunden. Die Datei mod install muss direkt im Spielordner von Sky Force liegen."
  set "M_NOBEP=FEHLER: BepInEx fehlt im Spielordner."
  set "S_NOBEP=Fehler. Bep in Ex fehlt im Spielordner."
) else (
  set "M_START=Installing the Sky Force accessibility mod, please wait ..."
  set "M_OK=Installed successfully. You can start Sky Force Reloaded now."
  set "S_OK=The mod was installed successfully. You can start Sky Force now."
  set "M_FAIL=ERROR while building. Details: BepInEx\plugins\SkyForceAccess\build_log.txt. If Sky Force is running, close it and try again."
  set "S_FAIL=Error while installing. If Sky Force is still open, please close the game and try again. Otherwise please send the file build log from the folder Bep in Ex, plugins, Sky Force Access."
  set "M_NOPLUG=ERROR: BepInEx\plugins\SkyForceAccess\src is missing. Please copy the contents of the GameFolder folder from the ZIP into the game folder."
  set "S_NOPLUG=Error. The mod was not found. Please copy everything from the Game Folder folder of the ZIP file into the Sky Force game folder."
  set "M_NOCSC=ERROR: .NET Framework 4 is missing."
  set "S_NOCSC=Error. The dot net framework 4 was not found."
  set "M_NOGAME=ERROR: game data not found. mod_install.bat must be directly in the Sky Force game folder."
  set "S_NOGAME=Error. The game data was not found. The file mod install must be directly in the Sky Force game folder."
  set "M_NOBEP=ERROR: BepInEx is missing in the game folder."
  set "S_NOBEP=Error. Bep in Ex is missing in the game folder."
)

if not exist "%PLUG%\src\Mod" goto noplugin
set "LOG=%PLUG%\build_log.txt"
echo SkyForceAccess build log > "%LOG%"
echo %M_START%

set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc

set "MANAGED="
for /d %%D in ("%GAME%*_Data") do if exist "%%~fD\Managed\Assembly-CSharp.dll" set "MANAGED=%%~fD\Managed"
if not defined MANAGED goto nogame
if not exist "%CORE%\BepInEx.dll" goto nobepinex

rem Remove files of older versions that this version replaces
if exist "%PLUG%\Mod_bauen.bat" del /q "%PLUG%\Mod_bauen.bat" >nul 2>&1
if exist "%PLUG%\Bauprotokoll.txt" del /q "%PLUG%\Bauprotokoll.txt" >nul 2>&1
if exist "%PLUG%\Quellcode" rd /s /q "%PLUG%\Quellcode" >nul 2>&1
if exist "%PLUG%\SkyForceAccess_LIESMICH.txt" del /q "%PLUG%\SkyForceAccess_LIESMICH.txt" >nul 2>&1
if exist "%PLUG%\SkyForceAccess_README.txt" del /q "%PLUG%\SkyForceAccess_README.txt" >nul 2>&1
if exist "%GAME%SkyForceAccess_Daten_sammeln.bat" del /q "%GAME%SkyForceAccess_Daten_sammeln.bat" >nul 2>&1
if exist "%GAME%SkyForceAccess_Daten_sammeln.ps1" del /q "%GAME%SkyForceAccess_Daten_sammeln.ps1" >nul 2>&1

echo Game data: "%MANAGED%" >> "%LOG%"
echo. >> "%LOG%"
echo === Mod (SkyForceAccess.dll) === >> "%LOG%"
"%CSC%" /nologo /codepage:65001 /target:library /optimize+ /nostdlib+ /noconfig /warn:1 /out:"%PLUG%\SkyForceAccess.dll" /reference:"%MANAGED%\mscorlib.dll" /reference:"%MANAGED%\System.dll" /reference:"%MANAGED%\System.Core.dll" /reference:"%MANAGED%\System.Xml.dll" /reference:"%MANAGED%\UnityEngine.dll" /reference:"%MANAGED%\UnityEngine.UI.dll" /reference:"%MANAGED%\UnityEngine.Networking.dll" /reference:"%MANAGED%\Assembly-CSharp.dll" /reference:"%MANAGED%\Assembly-CSharp-firstpass.dll" /reference:"%MANAGED%\Rewired_Core.dll" /reference:"%CORE%\BepInEx.dll" /reference:"%CORE%\0Harmony.dll" /reference:"%CORE%\MonoMod.Utils.dll" /reference:"%CORE%\MonoMod.RuntimeDetour.dll" /reference:"%CORE%\Mono.Cecil.dll" /recurse:"%PLUG%\src\Mod\*.cs" >> "%LOG%" 2>&1
if errorlevel 1 goto fail

echo. >> "%LOG%"
echo === Speech server (SkyForceAccessSpeech.exe, 32 bit) === >> "%LOG%"
"%CSC%" /nologo /codepage:65001 /target:exe /platform:x86 /optimize+ /warn:1 /out:"%PLUG%\SkyForceAccessSpeech.exe" /recurse:"%PLUG%\src\Speech\*.cs" >> "%LOG%" 2>&1
if errorlevel 1 goto fail

echo. >> "%LOG%"
echo Build successful. >> "%LOG%"
echo.
echo %M_OK%
call :say "%S_OK%"
timeout /t 5 >nul
exit /b 0

:fail
echo.
echo %M_FAIL%
call :say "%S_FAIL%"
pause
exit /b 1

:noplugin
echo %M_NOPLUG%
call :say "%S_NOPLUG%"
pause
exit /b 1

:nocsc
echo %M_NOCSC% >> "%LOG%"
echo %M_NOCSC%
call :say "%S_NOCSC%"
pause
exit /b 1

:nogame
echo %M_NOGAME% >> "%LOG%"
echo %M_NOGAME%
call :say "%S_NOGAME%"
pause
exit /b 1

:nobepinex
echo %M_NOBEP% >> "%LOG%"
echo %M_NOBEP%
call :say "%S_NOBEP%"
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
