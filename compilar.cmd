@echo off
rem Recompila o widget com o compilador que ja vem no Windows.
rem Feche o widget antes (botao direito, Sair).
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:src\tokimetro.ico /resource:src\tokimetro.ico,icone /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /out:Tokimetro.exe src\*.cs
set ERRO=%ERRORLEVEL%
if "%ERRO%"=="0" (echo Pronto: Tokimetro.exe) else (echo Falhou.)
if /i not "%~1"=="ci" pause
exit /b %ERRO%
