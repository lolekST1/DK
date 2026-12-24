# Same checks as run.sh, on a machine with neither Unity nor Mono: PowerShell 7 ships the
# Roslyn compiler, and Add-Type is a way to reach it.
#   pwsh -NoProfile -File Tools/HeadlessTests/run.ps1
$ErrorActionPreference = 'Stop'
$root = Resolve-Path "$PSScriptRoot/../.."

# Presentation is left out: it is checked by the real Unity compiler, and stubbing all of it
# would test the stubs.
$skip = 'GameBootstrap.cs', 'GameHud.cs', 'CameraRig.cs', 'PlayerTools.cs', 'RunSettings.cs'
$files = @("$PSScriptRoot/UnityStubs.cs", "$PSScriptRoot/TestHarness.cs") +
    (Get-ChildItem "$root/Assets/Scripts/*.cs" | Where-Object Name -notin $skip).FullName

Add-Type -Path $files -IgnoreWarnings -WarningAction SilentlyContinue
exit [TestHarness]::Main()
