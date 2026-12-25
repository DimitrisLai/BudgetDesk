@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0" || exit /b 2
set "MODE=packaged"
set "OUT=Windows-results.txt"
if /i "%~1"=="/rebuilt" (
  set "MODE=rebuilt"
  set "OUT=Windows-rebuilt-results.txt"
)
if not "%~1"=="" if /i not "%~1"=="/rebuilt" goto skip
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto skip
if not exist "WindowsRunner.cs" goto skip
if not exist "..\BudgetDesk.exe" goto skip
if not exist "SHA256SUMS.txt" goto skip
if exist "%OUT%" (
    choice /C YN /M "Keep the old report under a dated name and run new checks"
    if errorlevel 2 goto skip
    if not errorlevel 1 goto skip
)
set "TD=%TEMP%\BudgetDesk_Final_2_26_2_%RANDOM%_%RANDOM%_%RANDOM%"
mkdir "%TD%" || goto skip
if "%MODE%"=="rebuilt" (
    call Rebuild-Windows.cmd /quiet
    if errorlevel 1 goto fail
)
"%CSC%" /nologo /target:exe /platform:anycpu /langversion:5 /codepage:65001 /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /out:"%TD%\WindowsRunner.exe" WindowsRunner.cs
if errorlevel 1 goto fail
echo Leave the desktop unlocked. Do not interact with test windows.
"%TD%\WindowsRunner.exe" "%CSC%" "%TD%" "%MODE%"
if errorlevel 1 goto fail
set "RC=0"
echo Report: Support\%OUT%
goto done
:fail
set "RC=1"
echo FAIL - See the messages above. Only a fresh report with all suites passed counts.
:done
del /q "%TD%\*.exe" >nul 2>&1
rmdir "%TD%" >nul 2>&1
pause
exit /b %RC%
:skip
echo SKIP - No new result. Cancelled or missing compiler, package, or writable folder.
pause
exit /b 2
