# Builds the mod with the C# compiler that ships with Windows and installs it in Documents\Parkitect\Mods.
param([string]$ParkitectPath, [string]$OutPath)
$ErrorActionPreference = 'Stop'
$id = 'H-POPS@PerspectiveCamera'
if (-not $ParkitectPath) {
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam').SteamPath
    $libraries = Select-String "$steam\steamapps\libraryfolders.vdf" -Pattern '"path"\s+"(.+)"' | ForEach-Object { $_.Matches[0].Groups[1].Value -replace '\\\\', '\' }
    $ParkitectPath = $libraries | ForEach-Object { "$_\steamapps\common\Parkitect" } | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $ParkitectPath) { throw 'Parkitect not found: pass -ParkitectPath' }
}
if (-not $OutPath) { $OutPath = Join-Path ([Environment]::GetFolderPath('MyDocuments')) "Parkitect\Mods\$id" }
New-Item -ItemType Directory -Force $OutPath | Out-Null
$managed = Join-Path $ParkitectPath 'Parkitect_Data\Managed'
$refs = 'mscorlib','netstandard','System','System.Core','Parkitect','ThirdParty','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.PhysicsModule','UnityEngine.TextRenderingModule','UnityEngine.UI','UnityEngine.UIModule' |
    ForEach-Object { '/r:' + (Join-Path $managed "$_.dll") }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib+ /target:library /optimize+ "/out:$OutPath\$id.dll" $refs (Get-ChildItem "$PSScriptRoot\PerspectiveCamera\*.cs").FullName
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
"Installed: $OutPath\$id.dll"
