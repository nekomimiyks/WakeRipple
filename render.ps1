Set-Location $PSScriptRoot
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:Render /codepage:65001 /r:System.Security.dll /win32icon:WakeRipple.ico /out:Render.exe /resource:Translations.txt,translations /resource:hero.png,hero /resource:radar.png,radar /resource:WakeRipple.png,logo Sync.cs Discovery.cs Interface.cs Names.cs Devices.cs TvInput.cs Language.cs Screens.cs
if ($LASTEXITCODE) {throw "Render build failed"}
.\Render.exe
if($LASTEXITCODE){throw "Render failed"}
Remove-Item -LiteralPath "$PSScriptRoot\Render.exe"
