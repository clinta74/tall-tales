@echo off
rem Builds the storyboard from the game data and opens it: the whole story (acts, quests, every
rem map's people and what they say, set pieces, every conversation, the story flags) on one page
rem for reading and reviewing. Run it again after changing the story; notes made on the page stay.
rem   storyboard            build it and open it
rem   storyboard --no-open  just build it (builds\storyboard.html)
setlocal
cd /d "%~dp0"
python tools\storyboard\build.py
if errorlevel 1 (
  echo The storyboard couldn't be built: see above.
  exit /b 1
)
if /i not "%~1"=="--no-open" start "" "%~dp0builds\storyboard.html"
