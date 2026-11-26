@echo off
rem Play-tests the game: builds it, imports any new art, then starts it in a window.
rem   play                    play as normal (your own saves, intro and all)
rem   play --skip-intro       anything after "play" goes to the game (see the README's launch options)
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

echo Starting Tall Tales...
call "%~dp0tales.cmd" -- %*
