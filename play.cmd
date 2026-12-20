@echo off
rem Play-tests the game: builds it, imports any new art, then starts it in a window.
rem   play                    play as normal (your own saves, intro and all)
rem   play --skip-intro       anything after "play" goes to the game (see the README's launch options)
rem   play quill              start at a checkpoint in the story, levelled and geared for it
rem   play quill --level=25   ...at another level; --party=gran,sue picks who's on the field
rem   play list               list the checkpoints (game/data/checkpoints.json)
rem The build and import take a few seconds even when nothing's changed. They keep the game from
rem starting on old code, or going black over art rendered but not yet imported.
rem The game's log shows here; close the game window (or Ctrl+C) to get the prompt back.
setlocal
cd /d "%~dp0"

echo Building...
dotnet build game\TallTales.csproj -nologo -v q >"%TEMP%\tall-tales-build.log" 2>&1
if errorlevel 1 (
  type "%TEMP%\tall-tales-build.log"
  echo The build failed: see above.
  exit /b 1
)

echo Importing art...
call "%~dp0tales.cmd" --headless --import >"%TEMP%\tall-tales-import.log" 2>&1
if errorlevel 1 (
  type "%TEMP%\tall-tales-import.log"
  echo The import failed: see above.
  exit /b 1
)

if /i "%~1"=="list" (
  call "%~dp0tales.cmd" --headless -- --checkpoint=list 2>nul | findstr /v /b /c:"Godot Engine" /c:"Vulkan" /c:"OpenGL"
  exit /b 0
)

echo Starting Tall Tales...
call "%~dp0tales.cmd" -- %*
