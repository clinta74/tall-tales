@echo off
rem Builds the Windows installer: exports the game (export.cmd), then packs it with Inno Setup into
rem builds\TallTales-<version>-setup.exe.
rem   installer           version from the latest git tag (v1.2.0 -> 1.2.0), or 0.0.0-dev
rem   installer 1.2.0     that version
rem Needs Inno Setup 6: winget install JRSoftware.InnoSetup (or set ISCC to its ISCC.exe).
rem The release workflow (.github/workflows/release.yml) does the same on a v* tag.
setlocal
cd /d "%~dp0"

set "VERSION=%~1"
if not defined VERSION (
  for /f "usebackq delims=" %%v in (`git describe --tags --abbrev^=0 2^>nul`) do set "VERSION=%%v"
)
if not defined VERSION set "VERSION=0.0.0-dev"
if /i "%VERSION:~0,1%"=="v" set "VERSION=%VERSION:~1%"

if not defined ISCC (
  for %%p in ("%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe") do (
    if not defined ISCC if exist "%%~p" set "ISCC=%%~p"
  )
)
if not defined ISCC (
  for /f "delims=" %%i in ('where iscc 2^>nul') do if not defined ISCC set "ISCC=%%i"
)
if not defined ISCC (
  echo Inno Setup wasn't found. Install it with: winget install JRSoftware.InnoSetup
  echo or set ISCC to its ISCC.exe.
  exit /b 1
)

rem The game reads its version back for the update check; a pre-release (1.2.0-beta.1) or
rem 0.0.0-dev counts as a development build, which doesn't check.
set "GameVersion=%VERSION%"
call "%~dp0export.cmd" || exit /b 1
"%ISCC%" /Q "/DVersion=%VERSION%" "%~dp0tools\installer\TallTales.iss" || (
  echo The installer failed to build.
  exit /b 1
)
echo Built builds\TallTales-%VERSION%-setup.exe
