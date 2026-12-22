@echo off
rem Put this folder's files into the official repo and push them. Needs git and a GitHub login with access.
setlocal
set SRC=%~dp0.
set DST=%TEMP%\moonlight-publish-%RANDOM%
call "%SRC%\build.bat" || goto :fail
if not exist "%SRC%\Moonlight.exe" goto :fail
git clone https://github.com/melandroTools/Moonlight-Roblox-launcher.git "%DST%" || goto :fail
robocopy "%SRC%" "%DST%" /E /XD .git /XF *.exe >nul
cd /d "%DST%"
git add -A
git status --short
set /p OK=Push these changes? (y/n) 
if /i not "%OK%"=="y" exit /b 0
git commit -m "Moonlight 2.2 dev build" || goto :fail
git push || goto :fail
git tag v2.2.0-dev || goto :fail
git push origin v2.2.0-dev || goto :fail
echo Pushed.
pause
exit /b 0
:fail
echo Something failed. Copy the messages above.
pause
exit /b 1
