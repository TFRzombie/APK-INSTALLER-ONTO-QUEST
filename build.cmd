@echo off
setlocal
cd /d "%~dp0"

echo 1/3 Build the app
dotnet build source -c Release -t:Rebuild -nologo
if errorlevel 1 goto fail

echo 2/3 Test the app
"source\bin\Release\net48\Quest APK Installer.exe" --selftest
if errorlevel 1 goto fail

if not exist installer\app mkdir installer\app
if not exist dist mkdir dist
copy /Y "source\bin\Release\net48\Quest APK Installer.exe" "installer\app\Quest APK Installer.exe" >nul
if errorlevel 1 goto fail

echo 3/3 Build the setup
set "MAKENSIS=%~1"
if defined MAKENSIS goto have
where makensis >nul 2>nul
if errorlevel 1 (
  echo makensis was not found.
  echo Run: .\build.cmd "C:\path\to\makensis.exe"
  goto fail
)
set "MAKENSIS=makensis"
:have
pushd installer
"%MAKENSIS%" installer.nsi
set "RC=%ERRORLEVEL%"
popd
if not "%RC%"=="0" goto fail

echo.
echo Done.
echo App:   source\bin\Release\net48\Quest APK Installer.exe
echo Setup: dist\Quest APK Installer Setup.exe
exit /b 0

:fail
echo.
echo Build failed.
exit /b 1
