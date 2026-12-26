@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /r:System.Web.dll /r:System.Web.Extensions.dll /r:System.Security.dll /win32icon:Orbit.ico /win32manifest:dpi.manifest /define:TEST /target:exe /out:Check.exe *.cs
if errorlevel 1 exit /b 1
Check.exe --test
exit /b %errorlevel%
