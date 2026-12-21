@echo off
setlocal
if "%UNITY_EDITOR%"=="" (
  echo Set UNITY_EDITOR to the path of Unity.exe, for example:
  echo set UNITY_EDITOR=C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe
  exit /b 2
)
if not exist "%~dp0Build" mkdir "%~dp0Build"
"%UNITY_EDITOR%" -batchmode -nographics -quit -projectPath "%~dp0" -executeMethod GaBuild.BuildWindows -logFile "%~dp0Build\unity-build.log"
if errorlevel 1 (
  echo Unity build failed. See "%~dp0Build\unity-build.log"
  exit /b 1
)
echo Built "%~dp0Build\GoldenAcres.exe"
endlocal
