# Follow the BepInEx log of the game copy (Ctrl+C to stop).
$root = Split-Path $PSScriptRoot -Parent
[xml]$props = Get-Content "$root\local.props"
$log = "$($props.Project.PropertyGroup.GameDir)\BepInEx\LogOutput.log"
while (-not (Test-Path $log)) { Start-Sleep 1 }
Get-Content $log -Wait -Tail 50
