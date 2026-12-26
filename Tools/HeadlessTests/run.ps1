# Checks the game rules on a machine without Unity: PowerShell 7 ships the Roslyn compiler,
# and Add-Type is a way to reach it.
#   pwsh -NoProfile -File Tools/HeadlessTests/run.ps1
# The wars with another keeper take long, so they run beside the rest in a process of their own; -War is only them.
# -Campaign 0 and 1 play the whole campaign, one side of every fork each.
# With -Robots N it plays N whole runs with every strategy instead, and prints how they went;
# -Plan picks one strategy, -Map one of MapKind (or -Land one of LandId) and -Minutes prints every minute of it; -Merciless is the top difficulty.
# -Endless plays without end and -Under "Dark,Greed" with those burdens.
param([switch]$Endless, [string]$Under = '', [int]$Robots = 0, [string]$Plan = '', [string]$Map = 'Hollow', [string]$Land = '', [int]$Campaign = -1, [switch]$Minutes, [switch]$Merciless, [switch]$War)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path "$PSScriptRoot/../.."

# Presentation is left out: it is checked by the real Unity compiler, and stubbing all of it
# would test the stubs.
$skip = 'GameBootstrap.cs', 'GameHud.cs', 'CameraRig.cs', 'PlayerTools.cs', 'RunSettings.cs'
$files = (Get-ChildItem "$PSScriptRoot/*.cs").FullName +
    (Get-ChildItem "$root/Assets/Scripts/*.cs" | Where-Object Name -notin $skip).FullName

Add-Type -Path $files -IgnoreWarnings -WarningAction SilentlyContinue
if ($Merciless) { [RobotPlayer]::Merciless() }
[RobotPlayer]::Handicap($Endless, $Under)
if ($Campaign -ge 0) { exit [TestHarness]::PlayCampaign($Campaign) }
if ($Robots -and $Land) { exit [TestHarness]::RobotsIn($Land, $Robots, $Plan, $Minutes) }
if ($Robots) { exit [TestHarness]::Robots($Robots, $Plan, $Minutes, $Map) }
if ($War) { exit [TestHarness]::War() }

$log = New-TemporaryFile
$beside = Start-Process pwsh -ArgumentList '-NoProfile', '-File', "`"$PSCommandPath`"", '-War' -RedirectStandardOutput $log -NoNewWindow -PassThru
$null = $beside.Handle
$code = [TestHarness]::Main()
$beside.WaitForExit()
Get-Content $log
Remove-Item $log
exit ($code -bor $beside.ExitCode)
