@echo off
rem Launches Godot .NET on this project.
rem   tales           open the editor
rem   tales <args>    run the game with those args, e.g. "tales --" or "tales --headless --import"
rem Godot .NET looks for its GodotSharp folder next to the executable it was launched as, so
rem starting it through winget's "godot" symlink fails with ".NET: Assemblies not found". This
rem resolves the link to the real executable. Set GODOT to use a specific one instead.
setlocal
if not defined GODOT (
  for /f "usebackq delims=" %%i in (`powershell -NoProfile -Command "$c = Get-Command godot -ErrorAction SilentlyContinue; if ($c) { $f = Get-Item $c.Source; if ($f.Target) { $f.Target } else { $f.FullName } }"`) do set "GODOT=%%i"
)
if not defined GODOT (
  echo Godot .NET wasn't found. Install it with: winget install GodotEngine.GodotEngine.Mono
  echo or set GODOT to its executable.
  exit /b 1
)
if "%~1"=="" (
  start "" "%GODOT%" --path "%~dp0game" --editor
) else (
  "%GODOT:.exe=_console.exe%" --path "%~dp0game" %*
)
