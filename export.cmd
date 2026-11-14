@echo off
rem Builds the Windows release of Tall Tales into builds\windows\ (TallTales.exe and its .NET files).
rem Needs Godot .NET's export templates for this Godot version: in the editor, Editor > Manage
rem Export Templates > Download and Install.
setlocal
if not exist "%~dp0builds\windows" mkdir "%~dp0builds\windows"
call "%~dp0tales.cmd" --headless --export-release "Windows Desktop" "%~dp0builds\windows\TallTales.exe"
if errorlevel 1 (
  echo Export failed.
  exit /b 1
)
echo Built builds\windows\TallTales.exe
