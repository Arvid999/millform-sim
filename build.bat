@echo off
setlocal
cd /d "%~dp0"
set "SW=C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS"
if not exist "%SW%\api\redist\SolidWorks.Interop.sldworks.dll" (
  echo Hittar inte SolidWorks i %SW%
  pause
  exit /b 1
)
set "MSBUILD="
for %%P in (
  "%ProgramFiles%\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
  "%ProgramFiles%\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
  "%ProgramFiles%\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
) do if exist %%~P set "MSBUILD=%%~P"
if "%MSBUILD%"=="" (
  echo Hittar inte Visual Studio.
  pause
  exit /b 1
)
"%MSBUILD%" MillformAddin.csproj /restore /p:Configuration=Release /p:Platform=x64 /p:SolidWorksPath="%SW%"
if errorlevel 1 exit /b 1
set "DLL="
for /r "%~dp0bin" %%F in (MillformSw.dll) do set "DLL=%%F"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe" /codebase "%DLL%"
echo Klart. Starta om SolidWorks och kryssa i MILLFORM.
pause
