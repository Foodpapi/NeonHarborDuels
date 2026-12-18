@echo off
cd /d "%~dp0"
py -3 ImportCards.py %*
pause
