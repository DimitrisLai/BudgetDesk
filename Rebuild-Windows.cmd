@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0"
set "BUDGET_COMPILER=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%BUDGET_COMPILER%" set "BUDGET_COMPILER=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%BUDGET_COMPILER%" goto compiler_missing
if not exist "Source\StartupDiagnostics.cs" goto source_missing
echo Building Budget Desk with the Microsoft Windows C# compiler...
"%BUDGET_COMPILER%" /nologo /target:winexe /platform:anycpu /optimize+ /langversion:5 /codepage:65001 /win32manifest:Source\app.manifest /win32icon:Source\BudgetDesk.ico /out:BudgetDesk.rebuilt.exe /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Security.dll /reference:System.Web.Extensions.dll Source\*.cs
if errorlevel 1 goto build_failed
if exist "BudgetDesk.exe.config" (copy /y "BudgetDesk.exe.config" "BudgetDesk.rebuilt.exe.config" >nul) else (copy /y "..\BudgetDesk.exe.config" "BudgetDesk.rebuilt.exe.config" >nul)
if errorlevel 1 goto build_failed
if errorlevel 1 goto build_failed
echo BudgetDesk 2.026.5 Final built in Support as BudgetDesk.rebuilt.exe.
echo The packaged executable was left unchanged.
if /i not "%~1"=="/quiet" pause
exit /b 0

:compiler_missing
echo The Microsoft .NET Framework C# compiler could not be found.
echo The included BudgetDesk.exe can still be tried with Start-BudgetDesk.cmd.
echo Official .NET Framework download: https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48
goto failed

:source_missing
echo Source files are missing. Extract the entire ZIP before running this command.
goto failed

:build_failed
echo The Windows build failed. The original executable was left in place.
goto failed


:failed
if /i not "%~1"=="/quiet" pause
exit /b 1
