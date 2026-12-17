<#
 Recreates the modding copy of Slime Rancher (clean game + BepInEx 5.4.23.6).
 Needs: a Steam install of Slime Rancher that has NOT been modified by other mods (verify files in Steam first),
 and BepInEx_win_x64_5.4.23.6.zip downloaded from https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6
 Usage: .\scripts\setup-game-copy.ps1 -Source "<steam-library>\steamapps\common\Slime Rancher" -Dest "<projects>\SlimeRancherVR-Game" -BepInExZip "$HOME\Downloads\BepInEx_win_x64_5.4.23.6.zip"
#>
param([Parameter(Mandatory)]$Source, [Parameter(Mandatory)]$Dest, [Parameter(Mandatory)]$BepInExZip)
robocopy $Source $Dest /E /NFL /NDL /NJH /NP | Out-Null
Expand-Archive $BepInExZip -DestinationPath $Dest -Force
Set-Content "$Dest\steam_appid.txt" "433340" -NoNewline -Encoding ascii
New-Item -ItemType Directory "$Dest\BepInEx\config","$Dest\BepInEx\plugins" -Force | Out-Null
@"
[Logging.Console]
Enabled = true

[Logging.Disk]
Enabled = true
WriteUnityLog = true
"@ | Set-Content "$Dest\BepInEx\config\BepInEx.cfg" -Encoding ascii
Write-Host "Done. Set GameDir in local.props to $Dest"
