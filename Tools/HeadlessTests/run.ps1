# Checks the game rules on a machine without Unity: PowerShell 7 ships the Roslyn compiler,
# and Add-Type is a way to reach it.
#   pwsh -NoProfile -File Tools/HeadlessTests/run.ps1
# The wars with another keeper, the outings, what those are worth and the sieges take long, so each run beside the rest in a process of their own;
# -War, -Outings, -Balance and -Siege gate, tunnel, water, rush or idle are only them.
# -Campaign 0 and 1 play the whole campaign, one side of every fork each; with -Trips they go on outings where a land has any.
# With -Robots N it plays N whole runs with every strategy instead, and prints how they went;
# -Plan picks one strategy, -Map one of MapKind (or -Land one of LandId) and -Minutes prints every minute of it and the report a player would get; -Merciless is the top difficulty.
# -Endless plays without end and -Under "Dark,Greed" with those burdens.
param([switch]$Endless, [string]$Under = '', [int]$Robots = 0, [string]$Plan = '', [string]$Map = 'Hollow', [string]$Land = '', [int]$Campaign = -1, [switch]$Trips, [switch]$Minutes, [switch]$Merciless, [switch]$War, [switch]$Outings, [switch]$Balance, [string]$Siege = '')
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
if ($Campaign -ge 0) { exit [TestHarness]::PlayCampaign($Campaign, $Trips) }
if ($Robots -and $Land) { exit [TestHarness]::RobotsIn($Land, $Robots, $Plan, $Minutes) }
if ($Robots) { exit [TestHarness]::Robots($Robots, $Plan, $Minutes, $Map) }
if ($War) { exit [TestHarness]::War() }
if ($Outings) { exit [TestHarness]::OutingChecks() }
if ($Balance) { exit [TestHarness]::OutingBalance() }
if ($Siege) { exit [TestHarness]::Siege($Siege) }

$beside = foreach ($part in '-War', '-Outings', '-Balance', '-Siege gate', '-Siege tunnel', '-Siege water', '-Siege rush', '-Siege idle') {
    $log = New-TemporaryFile
    $process = Start-Process pwsh -ArgumentList (@('-NoProfile', '-File', "`"$PSCommandPath`"") + $part.Split(' ')) -RedirectStandardOutput $log -NoNewWindow -PassThru
    $null = $process.Handle
    @{ Process = $process; Log = $log }
}
$code = [TestHarness]::Main()
foreach ($part in $beside) {
    $part.Process.WaitForExit()
    Get-Content $part.Log
    Remove-Item $part.Log
    $code = $code -bor $part.Process.ExitCode
}
exit $code
