@echo off
setlocal
set "game=%~dp0PolarityFacility.exe"
if not exist "%game%" set "game=%~dp0..\..\Build\Windows-Campaign\PolarityFacility.exe"
if not exist "%game%" (
    echo Build the Windows campaign first. See HANDOFF.md.
    exit /b 1
)
start "" "%game%" -platformTrial
