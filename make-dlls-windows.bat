@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0make_dlls_windows.ps1"
set "exitCode=%ERRORLEVEL%"
if not "%exitCode%"=="0" (
    echo.
    echo make_dlls_windows.ps1 failed with exit code %exitCode%. See "%~dp0script_debug.log".
    REM Keep the window open when the batch file was double-clicked from Explorer.
    echo %CMDCMDLINE% | find /i "%~nx0" >nul && pause
)
exit /b %exitCode%
