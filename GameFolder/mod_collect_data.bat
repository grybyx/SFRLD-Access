@echo off
rem SFRLD-Access (SkyForceAccess): collects the mod's logs and settings into a ZIP on the desktop.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0mod_collect_data.ps1"
