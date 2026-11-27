@echo off
setlocal EnableExtensions
rem ---------------------------------------------------------------
rem  SFRLD-Access (SkyForceAccess) - removes the mod from the game folder.
rem  The game itself and your save games stay untouched.
rem  If other BepInEx mods are installed, BepInEx itself is kept.
rem  Messages follow the Windows display language (German or English).
rem ---------------------------------------------------------------
cd /d "%~dp0"
set "GAME=%~dp0"
set "PLUG=%GAME%BepInEx\plugins\SkyForceAccess"
call :lang

if "%DE%"=="1" (
  set "KEYS=JN"
  set "M_ASK=Sky Force Zugaenglichkeits-Mod entfernen? J = ja, N = nein."
  set "S_ASK=Soll der Sky Force Mod entfernt werden? Taste J heisst ja, Taste N heisst nein."
  set "M_DONE=Der Mod und BepInEx sind entfernt. Sky Force startet wieder ohne Mod."
  set "S_DONE=Der Mod ist entfernt. Sky Force startet wieder ohne Mod."
  set "M_KEEP=Der Mod ist entfernt. BepInEx bleibt, weil noch andere Mods im Ordner plugins liegen."
  set "S_KEEP=Der Mod ist entfernt. Bep in Ex bleibt, weil noch andere Mods installiert sind."
  set "M_CANCEL=Abgebrochen, nichts wurde geaendert."
  set "S_CANCEL=Abgebrochen. Alles bleibt, wie es war."
  set "M_LOCKED=Einige Dateien sind gesperrt. Bitte Sky Force beenden und mod_uninstall.bat noch einmal starten."
  set "S_LOCKED=Einige Dateien sind noch in Benutzung. Bitte Sky Force beenden und die Deinstallation noch einmal starten."
) else (
  set "KEYS=YN"
  set "M_ASK=Remove the Sky Force accessibility mod? Y = yes, N = no."
  set "S_ASK=Remove the Sky Force mod? Press Y for yes or N for no."
  set "M_DONE=The mod and BepInEx have been removed. Sky Force starts without the mod again."
  set "S_DONE=The mod has been removed. Sky Force starts without the mod again."
  set "M_KEEP=The mod has been removed. BepInEx stays because other mods are in the plugins folder."
  set "S_KEEP=The mod has been removed. Bep in Ex stays because other mods are installed."
  set "M_CANCEL=Cancelled, nothing was changed."
  set "S_CANCEL=Cancelled. Nothing was changed."
  set "M_LOCKED=Some files are locked. Please close Sky Force and run mod_uninstall.bat again."
  set "S_LOCKED=Some files are still in use. Please close Sky Force and run the uninstaller again."
)

echo %M_ASK%
call :say "%S_ASK%"
choice /c %KEYS% /n
if errorlevel 2 goto cancel

rem Are there other BepInEx plugins?
set "OTHERS="
if exist "%GAME%BepInEx\plugins" (
  for /f "delims=" %%P in ('dir /b "%GAME%BepInEx\plugins" 2^>nul') do if /i not "%%P"=="SkyForceAccess" set "OTHERS=1"
)

if exist "%PLUG%" rd /s /q "%PLUG%"
if exist "%PLUG%" goto locked

if defined OTHERS goto keepbepinex
if exist "%GAME%winhttp.dll" del /q "%GAME%winhttp.dll"
if exist "%GAME%winhttp.dll" goto locked
if exist "%GAME%doorstop_config.ini" del /q "%GAME%doorstop_config.ini"
if exist "%GAME%.doorstop_version" del /q "%GAME%.doorstop_version"
if exist "%GAME%changelog.txt" del /q "%GAME%changelog.txt"
if exist "%GAME%BepInEx" rd /s /q "%GAME%BepInEx"
:keepbepinex
for %%F in (mod_collect_data.bat mod_collect_data.ps1 SkyForceAccess_Daten_sammeln.bat SkyForceAccess_Daten_sammeln.ps1 mod_install.bat) do if exist "%GAME%%%F" del /q "%GAME%%%F"

echo.
if defined OTHERS (
  echo %M_KEEP%
  call :say "%S_KEEP%"
) else (
  echo %M_DONE%
  call :say "%S_DONE%"
)
timeout /t 5 >nul
rem finally delete this file itself
(goto) 2>nul & del /q "%~f0"

:cancel
echo %M_CANCEL%
call :say "%S_CANCEL%"
timeout /t 3 >nul
exit /b 0

:locked
echo.
echo %M_LOCKED%
call :say "%S_LOCKED%"
pause
exit /b 1

:lang
set "DE=0"
for /f "usebackq delims=" %%L in (`powershell -NoProfile -Command "(Get-UICulture).TwoLetterISOLanguageName"`) do if /i "%%L"=="de" set "DE=1"
exit /b 0

:say
powershell -NoProfile -Command "(New-Object -ComObject SAPI.SpVoice).Speak('%~1') | Out-Null" >nul 2>&1
exit /b 0
