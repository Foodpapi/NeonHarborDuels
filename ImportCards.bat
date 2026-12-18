@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "check=import sys; sys.exit(sys.version_info[:2] < (3,8))"
set "opts="
if exist ".venv\Scripts\python.exe" (
    set "exe=.venv\Scripts\python.exe"
    ".venv\Scripts\python.exe" -c "%check%" >nul 2>&1 && goto run
)
py -3 -c "%check%" >nul 2>&1 && goto launcher
for /d %%D in ("%LocalAppData%\Programs\Python\Python*" "%ProgramFiles%\Python*" "C:\Python*") do (
    if exist "%%~fD\python.exe" (
        set "exe=%%~fD\python.exe"
        "%%~fD\python.exe" -c "%check%" >nul 2>&1 && goto run
    )
)
for %%P in (python python3) do (
    set "exe=%%P"
    %%P -c "%check%" >nul 2>&1 && goto run
)
echo Python 3.8 or newer was not found.
echo Install Python 3 from https://www.python.org/downloads/windows/
echo Enable Add Python to PATH if offered. Then reopen this file.
pause
exit /b 1

:launcher
set "exe=py"
set "opts=-3"

:run
"%exe%" %opts% "ImportCards.py" %*
set "result=%errorlevel%"
if not "%result%"=="0" echo Import failed. See the message above.
pause
exit /b %result%
