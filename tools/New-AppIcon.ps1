# Run in Windows PowerShell or pwsh -STA from a Windows desktop.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase

function New-IconGradient([string]$Start, [string]$End, [double]$Angle) {
    return [Windows.Media.LinearGradientBrush]::new(
        [Windows.Media.ColorConverter]::ConvertFromString($Start),
        [Windows.Media.ColorConverter]::ConvertFromString($End), $Angle)
}

function New-IconFrame([int]$Size) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $drawing = $visual.RenderOpen()
    try {
        $drawing.PushTransform([Windows.Media.ScaleTransform]::new($Size / 256, $Size / 256))
        $tile = New-IconGradient '#21496C' '#081128' 62
        $edge = New-IconGradient '#5B92AE' '#162339' 65
        $glass = New-IconGradient '#0E203C' '#103452' 90
        $frame = New-IconGradient '#D8FFFB' '#59B5FF' 55
        $signal = New-IconGradient '#4FB8FF' '#53FFD1' 0
        $drawing.DrawRoundedRectangle($tile, [Windows.Media.Pen]::new($edge, 3),
            [Windows.Rect]::new(5,5,246,246), 59,59)
        $width = if ($Size -le 24) { 16 } else { 12 }
        $drawing.DrawRoundedRectangle($glass, [Windows.Media.Pen]::new($frame, $width),
            [Windows.Rect]::new(33,49,190,126), 20,20)
        $drawing.DrawRoundedRectangle($frame, $null, [Windows.Rect]::new(113,178,30,30), 2,2)
        $drawing.DrawRoundedRectangle($frame, $null, [Windows.Rect]::new(76,201,104,15), 7.5,7.5)
        $pulse = [Windows.Media.Geometry]::Parse('M 58,120 H 90 L 110,78 137,148 157,100 169,120 H 198')
        $pen = [Windows.Media.Pen]::new($signal, ($width + 2))
        $pen.StartLineCap = $pen.EndLineCap = [Windows.Media.PenLineCap]::Round
        $pen.LineJoin = [Windows.Media.PenLineJoin]::Round
        $drawing.DrawGeometry($null, $pen, $pulse)
        $drawing.Pop()
    } finally { $drawing.Close() }

    $image = [Windows.Media.Imaging.RenderTargetBitmap]::new($Size,$Size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $image.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
    $stream = [IO.MemoryStream]::new()
    try {
        $encoder.Save($stream)
        return ,$stream.ToArray()
    } finally { $stream.Dispose() }
}

# ICO directory with 32-bit PNG frames. A zero dimension indicates 256 pixels.
$sizes = 16,20,24,32,40,48,64,96,128,256
$frames = foreach ($size in $sizes) { New-IconFrame $size }
$assets = Join-Path $PSScriptRoot '../src/MonitoringPC365/Assets'
[void][IO.Directory]::CreateDirectory($assets)
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $assets 'MonitoringPC365.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $side = [byte]($sizes[$i] % 256)
        $writer.Write($side)
        $writer.Write($side)
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$frames[$i].Length)
        $writer.Write([int]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
} finally { $writer.Dispose() }
[IO.File]::WriteAllBytes((Join-Path $assets 'Logo.png'), $frames[-1])
