@echo off
setlocal
set "game=%~dp0PolarityFacility.exe"
if not exist "%game%" set "game=%~dp0..\..\Build\Windows-SkyLift-v3\PolarityFacility.exe"
if not exist "%game%" (
    echo Build Sky Lift for Windows first. See HANDOFF.md.
    exit /b 1
)
start "" "%game%" -platformTrial
