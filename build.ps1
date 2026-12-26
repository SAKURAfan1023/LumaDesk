param([switch]$LocalDock,[switch]$Preview)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
if(!(Test-Path dist)){New-Item -ItemType Directory dist|Out-Null}
$flags=@()
if($LocalDock){
    if(!(Test-Path -LiteralPath ".\dist\DockModules.zip")){throw "See DOCK.md"}
    $flags=@('/define:LOCAL_DOCK','/resource:dist\DockModules.zip,DockModules','/resource:RuntimeFiles.txt,RuntimeFiles')
}
if($Preview){$flags+=@("/define:PREVIEW","/main:Demo")}
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$lib="$fx\WPF"
$refs=@('PresentationCore','PresentationFramework','WindowsBase')|ForEach-Object {"/r:$lib\$_.dll"}
$refs+=@('Windows.UI','Windows.Foundation','Windows.Graphics','Windows.System','Windows.Devices','Windows.Storage')|ForEach-Object {"/r:$env:WINDIR\System32\WinMetadata\$_.winmd"}
$refs+=@('System.Runtime','System.Numerics','System.Numerics.Vectors','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime')|ForEach-Object {"/r:$fx\$_.dll"}
$output=if($Preview){"dist\Preview.exe"}else{"dist\LumaDesk.exe"}
& "$fx\csc.exe" /nologo /target:winexe /platform:x86 /optimize+ /out:$output @flags /win32icon:Luma.ico /win32manifest:app.manifest @refs /r:System.IO.Compression.dll /r:System.Net.Http.dll /r:System.Xaml.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll /r:Microsoft.VisualBasic.dll *.cs
if($LASTEXITCODE){throw 'Build failed'}



