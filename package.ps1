param([string]$Iscc='ISCC.exe',[string]$MakeAppx='makeappx.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$stage="dist\preview-$([guid]::NewGuid())"
New-Item -Type Directory "$stage\Assets" | Out-Null
try{
& .\build.ps1
& $Iscc /Q installer\WakeRipple.iss
if($LASTEXITCODE){throw 'Setup failed'}
$metadata="$env:WINDIR\System32\WinMetadata"
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /define:STORE_BUILD /platform:x64 /codepage:65001 /r:System.Security.dll /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll "/r:$metadata\Windows.ApplicationModel.winmd" "/r:$metadata\Windows.Foundation.winmd" /win32icon:WakeRipple.ico "/out:$stage\WakeRipple.exe" /resource:Translations.txt,translations /resource:hero.png,hero /resource:radar.png,radar /resource:WakeRipple.png,logo Sync.cs Discovery.cs Interface.cs Names.cs Devices.cs Language.cs store\StartupRegistration.cs
if($LASTEXITCODE){throw 'MSIX build failed'}
Copy-Item store\AppxManifest.xml $stage
$img=[Drawing.Image]::FromFile("$PSScriptRoot\WakeRipple.png")
try{
foreach($n in 44,150,50){
 $name=if($n -eq 50){'StoreLogo'}else{"Square$($n)x$($n)Logo"}
 $bmp=[Drawing.Bitmap]::new($img,$n,$n)
 try{$bmp.Save("$PSScriptRoot\$stage\Assets\$name.png",[Drawing.Imaging.ImageFormat]::Png)
 }finally{$bmp.Dispose()}
}
}finally{$img.Dispose()}
& $MakeAppx pack /d $stage /p dist\WakeRipple-preview.msix /o
if($LASTEXITCODE){throw 'MSIX pack failed'}
}finally{
$resolved=(Resolve-Path -LiteralPath $stage).Path
if($resolved -eq (Join-Path $PSScriptRoot $stage) -and $stage -match '^dist[\\]preview-[0-9a-f-]{36}$'){
 Remove-Item -LiteralPath $resolved -Recurse -Force
}
}
