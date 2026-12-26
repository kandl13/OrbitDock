@echo off
setlocal
cd /d "%~dp0"
if not exist "..\OrbitDock.exe" (
    echo Build OrbitDock.exe with the launcher build.cmd first.
    exit /b 1
)
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:winexe /win32manifest:setup.manifest /win32icon:..\Orbit.ico /resource:..\OrbitDock.exe,OrbitDock.Payload /out:OrbitDock-Setup.exe Setup.cs
if errorlevel 1 exit /b 1
