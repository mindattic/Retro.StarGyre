# Builds Star Gyre with Unity 7 in batch mode (RSG-T5).
#   .\build.ps1                 Windows player  -> Build\Windows\StarGyre.exe
#   .\build.ps1 -Target Android landscape APK   -> Build\Android\StarGyre.apk
#   .\build.ps1 -Target Setup   only set the project up (URP, materials, scene, player settings)
# /release deploys the Windows player to R:\Apps\StarGyre.Game through run.ps1 instead.
param(
    [ValidateSet('Windows', 'Android', 'Setup')][string]$Target = 'Windows',
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\7000.0.0b1\Editor\Unity.exe"
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$method = @{ Windows = 'BuildWindows'; Android = 'BuildAndroid'; Setup = 'SetupAndExit' }[$Target]
$log = Join-Path $root "Logs\build-$($Target.ToLower()).log"
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
# Not -Wait: that also waits for the compiler server Unity leaves behind, ten idle minutes after the build is done.
$p = Start-Process -FilePath $Unity -PassThru -NoNewWindow -ArgumentList @(
    '-batchmode', '-nographics', '-projectPath', "`"$root`"",
    '-executeMethod', "StarGyre.EditorTools.BuildScript.$method", '-logFile', "`"$log`"")
$null = $p.Handle   # keeps ExitCode readable once it has exited
$p.WaitForExit()
if ($p.ExitCode -ne 0) { Get-Content $log -Tail 60; throw "Unity $Target build failed ($($p.ExitCode)); see $log" }
switch ($Target) {
    'Windows' { Write-Host "Built $(Join-Path $root 'Build\Windows\StarGyre.exe')" }
    'Android' { Write-Host "Built $(Join-Path $root 'Build\Android\StarGyre.apk')" }
    default   { Write-Host 'Project set up.' }
}
