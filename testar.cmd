@echo off
rem Compila e roda os testes.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /out:testes\Testes.exe testes\Testes.cs src\Uso.cs src\Config.cs src\Temas.cs src\Atualizacao.cs
set ERRO=%ERRORLEVEL%
if not "%ERRO%"=="0" goto fim
testes\Testes.exe
set ERRO=%ERRORLEVEL%
:fim
if not "%ERRO%"=="0" echo Falhou.
if /i not "%~1"=="ci" pause
exit /b %ERRO%
