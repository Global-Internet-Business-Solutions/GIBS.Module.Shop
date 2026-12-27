@echo off
setlocal
set "TargetFramework=%~1"
set "ProjectName=%~2"

powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "%~dp0release.ps1" -TargetFramework "%TargetFramework%" -ProjectName "%ProjectName%"
exit /b %errorlevel%