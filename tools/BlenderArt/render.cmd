@echo off
rem Renders the game's art with Blender into game\assets. Set BLENDER to use a specific Blender.
rem   tools\BlenderArt\render.cmd                 everything
rem   tools\BlenderArt\render.cmd only=lead,ground  just those sheets or atlases
setlocal
if not defined BLENDER (
  for /d %%d in ("%ProgramFiles%\Blender Foundation\Blender *") do set "BLENDER=%%d\blender.exe"
)
if not exist "%BLENDER%" (
  echo Blender wasn't found. Install Blender 4.2 or later, or set BLENDER to its blender.exe.
  exit /b 1
)
"%BLENDER%" -b --factory-startup -P "%~dp0render.py" -- "%~dp0..\..\game\assets" %*
