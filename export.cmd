@echo off
rem Builds the Windows release of Tall Tales into builds\windows\ (TallTales.exe and its .NET files).
rem Needs Godot .NET's export templates for this Godot version: in the editor, Editor > Manage
rem Export Templates > Download and Install.
setlocal
rem Godot's console wrapper doesn't return until every process it started has ended, and the
rem export's .NET build leaves the C# compiler server (and MSBuild nodes) running for minutes
rem afterwards, so the export would sit there after "[ DONE ] savepack". Build without them.
set "UseSharedCompilation=false"
set "MSBUILDDISABLENODEREUSE=1"
set "DOTNET_CLI_USE_MSBUILD_SERVER=0"
if not exist "%~dp0builds\windows" mkdir "%~dp0builds\windows"
call "%~dp0tales.cmd" --headless --export-release "Windows Desktop" "%~dp0builds\windows\TallTales.exe"
if errorlevel 1 (
  echo Export failed.
  exit /b 1
)
echo Built builds\windows\TallTales.exe
