param([string]$OutputPath = "WakeRipple23.exe")
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$source = [Drawing.Image]::FromFile("$PSScriptRoot\WakeRipple.png")
$sizes = 16,20,24,32,40,48,64,96,128,256
$out = $iconStream = $null
try {
    $iconStream = [IO.File]::Create("$PSScriptRoot\WakeRipple.ico")
    $out = [IO.BinaryWriter]::new($iconStream)
    $out.Write([int]65536)
    $out.Write([int16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $bitmap = $graphics = $stream = $null
        try {
        $bitmap = [Drawing.Bitmap]::new($size,$size)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $graphics.InterpolationMode = 'HighQualityBicubic'
        $graphics.PixelOffsetMode = 'HighQuality'
        $scale = $size / [Math]::Max($source.Width,$source.Height)
        $w = [int]($source.Width*$scale)
        $h = [int]($source.Height*$scale)
        $graphics.DrawImage($source,[Drawing.Rectangle]::new(($size-$w)/2,($size-$h)/2,$w,$h))
        $stream = [IO.MemoryStream]::new()
        $bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
        $out.Write([int](($size % 256)*257))
        $out.Write([int16]1)
        $out.Write([int16]32)
        $out.Write([int]$stream.Length)
        $out.Write([int]$offset)
        $pos = $out.BaseStream.Position
        $out.BaseStream.Position = $offset
        $out.Write($stream.ToArray())
        $offset += $stream.Length
        $out.BaseStream.Position = $pos
        } finally {
            if ($graphics) { $graphics.Dispose() }
            if ($bitmap) { $bitmap.Dispose() }
            if ($stream) { $stream.Dispose() }
        }
    }
} finally {
    try {
        if ($out) { $out.Dispose() } elseif ($iconStream) { $iconStream.Dispose() }
    } finally { $source.Dispose() }
}
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /r:System.Security.dll /win32icon:WakeRipple.ico "/out:$OutputPath" /resource:Translations.txt,translations /resource:hero.png,hero /resource:radar.png,radar /resource:WakeRipple.png,logo Sync.cs Discovery.cs Interface.cs Names.cs Devices.cs TvInput.cs Language.cs
if ($LASTEXITCODE) { throw 'Build failed' }
