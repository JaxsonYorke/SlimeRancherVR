<#
 Build the plugin (which deploys it into the game copy), then launch Slime Rancher from the game copy.
 Usage:  .\scripts\run.ps1            build + launch + follow the log
         .\scripts\run.ps1 -NoLaunch  build/deploy only
#>
param([switch]$NoLaunch, [switch]$NoLog)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
[xml]$props = Get-Content "$root\local.props"
$gameDir = $props.Project.PropertyGroup.GameDir

Get-Process SlimeRancher -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "Closing running SlimeRancher (pid $($_.Id))..."; $_ | Stop-Process -Force; Start-Sleep 2
}

dotnet build "$root\SlimeRancherVR.sln" -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
if ($NoLaunch) { return }

Remove-Item "$gameDir\BepInEx\LogOutput.log" -ErrorAction SilentlyContinue
Start-Process "$gameDir\SlimeRancher.exe" -WorkingDirectory $gameDir
Write-Host "Launched. BepInEx console + log: $gameDir\BepInEx\LogOutput.log"
if (-not $NoLog) { & "$PSScriptRoot\log.ps1" }
