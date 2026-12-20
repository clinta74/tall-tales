# Runs the game with scripted dev steps (see the README), in the background: a small window in the
# corner that never takes the keyboard focus, so you can keep working while it plays. It does this
# with a temporary game\override.cfg (Godot reads one at startup), removed again afterwards.
#
#   .\tools\play-steps.ps1 -Steps "wait:1.5,read,shot:C:/temp/a.png,quit" [-SaveDir C:\temp\saves] [-Intro] [-Extra --fake-update=1.2.0]
param(
    [Parameter(Mandatory)] [string]$Steps,
    [string]$SaveDir = "$env:TEMP\tall-tales-test-saves",
    [switch]$Intro,
    [string[]]$Extra = @()
)
$root = Split-Path -Parent $PSScriptRoot
$override = Join-Path $root "game\override.cfg"
@"
[display]

window/size/no_focus=true
window/size/window_width_override=640
window/size/window_height_override=360
window/size/initial_position_type=0
window/size/initial_position=Vector2i(16, 40)
"@ | Set-Content -Path $override -Encoding utf8
try {
    New-Item -ItemType Directory -Force $SaveDir | Out-Null
    $gameArgs = @("--", "--save-dir=$SaveDir", "--steps=$Steps")
    if (-not $Intro) { $gameArgs += "--skip-intro" }
    $gameArgs += $Extra
    & (Join-Path $root "tales.cmd") @gameArgs 2>&1
}
finally {
    Remove-Item $override -ErrorAction SilentlyContinue
}
