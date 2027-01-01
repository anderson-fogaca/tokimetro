@echo off
rem Recompila o widget com o compilador que ja vem no Windows.
rem Feche o widget antes (botao direito, Sair).
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:src\tokimetro.ico /resource:src\tokimetro.ico,icone /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /out:Tokimetro.exe src\*.cs
if errorlevel 1 (echo Falhou.) else (echo Pronto: Tokimetro.exe)
pause
