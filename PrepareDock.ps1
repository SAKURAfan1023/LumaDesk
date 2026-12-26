# Local development only. Never run the installer or start/stop a shell here.
param([Parameter(Mandatory=$true)][string]$WindhawkFolder)
$ErrorActionPreference='Stop'
$from=(Resolve-Path -LiteralPath $WindhawkFolder).Path
$to=Join-Path $PSScriptRoot 'dist\Dock'
$engine='Engine\1.7.3'
$store='AppData\Engine'
if(Test-Path -LiteralPath $to){throw 'Existing dist\Dock. Use a fresh source directory.'}
$profile=Get-Content -Raw -Encoding UTF8 -LiteralPath "$PSScriptRoot\DockProfile.json"|ConvertFrom-Json
$source=[IO.File]::ReadAllText("$PSScriptRoot\DockEngine.cs")
$approved=@{}
[regex]::Matches($source,'(?m)"([a-z0-9@-]+)_[0-9.]+_\d+\.dll ([A-F0-9]{64})"')|ForEach-Object {$approved[$_.Groups[1].Value]=$_.Groups[2].Value}
$modules=@()
foreach($id in $approved.Keys){
    $config=Join-Path $from "$store\Mods\$id.ini"
    if($id -like 'local@*' -and !(Test-Path -LiteralPath $config)){continue}
    $lines=[IO.File]::ReadAllLines($config)
    $dll=($lines|Where-Object {$_ -like 'LibraryFileName=*'}).Substring(16)
    if($dll -notmatch ('^'+[regex]::Escape($id)+'_[0-9.]+_\d+\.dll$')){throw "Unexpected filename for $id"}
    $binary=Join-Path $from "$store\Mods\64\$dll"
    if((Get-FileHash -LiteralPath $binary).Hash -ne $approved[$id]){
        if($id -like 'local@*'){Write-Warning 'Skipping unmatched optional local module';continue}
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
if($modules.Count -lt 4){throw 'Missing modules'}
foreach($arch in '32','64'){
    $lib=Join-Path $from "$engine\$arch\windhawk.dll"
    if((Get-AuthenticodeSignature -LiteralPath $lib).Status -ne 'Valid'){throw "Invalid signature for $arch"}
}
foreach($file in @("$engine\32\windhawk.dll","$engine\64\windhawk.dll","$engine\engine.ini")){
    if(!$source.Contains((Get-FileHash -LiteralPath (Join-Path $from $file)).Hash)){throw "Unexpected build or settings in $file"}
}
$dirs=@("$store\ModsWritable\mod-task","$store\ModsWritable\mod-status","$store\Symbols","Profiles\微光 Dock")
foreach($arch in '32','64'){$dirs+="$engine\$arch";$dirs+="$store\Mods\$arch"}
foreach($d in $dirs){New-Item -ItemType Directory -Path (Join-Path $to $d) -Force|Out-Null}
Copy-Item -LiteralPath "$from\$engine\engine.ini" -Destination "$to\$engine"
@("","[Settings]","LoggingVerbosity=0","Include=explorer.exe|ShellExperienceHost.exe|ShellHost.exe|StartMenuExperienceHost.exe","Exclude=*","ThreadAttachExempt=","InjectIntoCriticalProcesses=0","InjectIntoIncompatiblePrograms=0","InjectIntoGames=0")|Set-Content -LiteralPath "$to\$store\settings.ini" -Encoding Unicode
foreach($arch in '32','64'){
    foreach($f in 'windhawk.dll','symsrv_windhawk.dll','msdia140_windhawk.dll','symsrv.yes'){
        Copy-Item -LiteralPath "$from\$engine\$arch\$f" -Destination "$to\$engine\$arch"
    }
    foreach($f in 'libc++.whl','libunwind.whl','windhawk-mod-shim.dll'){
        Copy-Item -LiteralPath "$from\$store\Mods\$arch\$f" -Destination "$to\$store\Mods\$arch"
    }
}
foreach($m in $modules){
    Copy-Item -LiteralPath $m.path -Destination "$to\$store\Mods\64"
    $m.ini | Set-Content -LiteralPath "$to\$store\Mods\$($m.id).ini" -Encoding Unicode
}
Copy-Item -LiteralPath "$to\$store\Mods\taskbar-icon-size.ini" -Destination "$to\Profiles\微光 Dock"
'[Settings]','SafeMode=0'|Set-Content -LiteralPath "$to\AppData\settings.ini" -Encoding Unicode
Write-Output 'Local profile ready. Review settings and run .\build.ps1 -LocalDock'


