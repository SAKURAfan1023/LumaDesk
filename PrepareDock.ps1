# Local development only. Never run the installer or start/stop a shell here.
param([Parameter(Mandatory=$true)][string]$WindhawkFolder)
$ErrorActionPreference='Stop'
$from=(Resolve-Path -LiteralPath $WindhawkFolder).Path
$to=Join-Path $PSScriptRoot 'dist\DockInputs'
$engine='Engine\1.7.3'
$store='AppData\Engine'
if(Test-Path -LiteralPath $to){throw 'Existing dist\DockInputs. Use a fresh source directory.'}
$profile=Get-Content -Raw -Encoding UTF8 -LiteralPath "$PSScriptRoot\DockProfile.json"|ConvertFrom-Json
$source=[IO.File]::ReadAllText("$PSScriptRoot\DockEngine.cs")
$approved=@{}
[regex]::Matches($source,'(?m)"([a-z0-9@-]+)_[0-9.]+_\d+\.dll ([A-F0-9]{64})"')|ForEach-Object {$approved[$_.Groups[1].Value]=$_.Groups[2].Value}
$modules=@()
foreach($id in $approved.Keys){
    $config=Join-Path $from "$store\Mods\$id.ini"
    $lines=[IO.File]::ReadAllLines($config)
    $dll=($lines|Where-Object {$_ -like 'LibraryFileName=*'}).Substring(16)
    if($dll -notmatch ('^'+[regex]::Escape($id)+'_[0-9.]+_\d+\.dll$')){throw "Unexpected filename for $id"}
    $binary=Join-Path $from "$store\Mods\64\$dll"
    if((Get-FileHash -LiteralPath $binary).Hash -ne $approved[$id]){
        throw "Unsupported version of $id. See DOCK.md."
    }
    $targets=switch($id){
        'windows-11-notification-center-styler' {'ShellExperienceHost.exe|ShellHost.exe'}
        'shell-flyout-positions' {'explorer.exe|ShellExperienceHost.exe|ShellHost.exe|StartMenuExperienceHost.exe'}
        default {'explorer.exe'}
    }
    $ver=($dll -split '_')[1]
    $ini=@('[Mod]',"LibraryFileName=$dll",'Disabled=0',"Include=$targets",'Exclude=','Architecture=x86-64',"Version=$ver",'SettingsChangeTime=1','','[Settings]')
    if($id -notlike 'local@*'){$ini+=$profile.$id.settings}
    $modules+=@{id=$id;path=$binary;ini=$ini}
}
if($modules.Count -ne 5){throw 'Missing modules'}
foreach($dir in @("$store\Mods\64","Profiles\微光 Dock",$engine)){
    New-Item -ItemType Directory -Path (Join-Path $to $dir) -Force | Out-Null
}
function Write-DockIni([string]$file,[string[]]$lines) {
    [IO.File]::WriteAllText($file,($lines -join "`r`n")+"`r`n",[Text.Encoding]::Unicode)
}
Write-DockIni "$to\$engine\engine.ini" @("","[Storage]","Portable=1","AppDataPath=..\..\AppData\Engine")
Write-DockIni "$to\$store\settings.ini" @("","[Settings]","LoggingVerbosity=0","Include=explorer.exe|ShellExperienceHost.exe|ShellHost.exe|StartMenuExperienceHost.exe","Exclude=*","ThreadAttachExempt=","InjectIntoCriticalProcesses=0","InjectIntoIncompatiblePrograms=0","InjectIntoGames=0")
foreach($m in $modules){
    Copy-Item -LiteralPath $m.path -Destination "$to\$store\Mods\64"
    Write-DockIni "$to\$store\Mods\$($m.id).ini" $m.ini
}
Copy-Item -LiteralPath "$to\$store\Mods\taskbar-icon-size.ini" -Destination "$to\Profiles\微光 Dock"
Write-DockIni "$to\AppData\settings.ini" @('[Settings]','SafeMode=0')
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($to,"$PSScriptRoot\dist\DockModules.zip",[IO.Compression.CompressionLevel]::Optimal,$false,[Text.Encoding]::UTF8)
Write-Output 'Five modules and clean settings ready. Run .\build.ps1 -LocalDock'


