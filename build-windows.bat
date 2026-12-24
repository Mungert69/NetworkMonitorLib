@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build_windows.ps1" %*
set "exitCode=%ERRORLEVEL%"
if not "%exitCode%"=="0" (
    echo.
    echo build_windows.ps1 failed with exit code %exitCode%. See "%~dp0windows_build.log".
    REM Keep the window open when the batch file was double-clicked from Explorer.
    echo %CMDCMDLINE% | find /i "%~nx0" >nul && pause
)
exit /b %exitCode%
