# Run with Windows PowerShell. The approved PNG is also the lossless 256px ICO frame.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Reference\Royal-Siam-KQ.png'
$art = [Windows.Media.Imaging.BitmapFrame]::Create([Uri]$source)
if ($art.PixelWidth -ne 256 -or $art.PixelHeight -ne 256) { throw 'Expected a 256px reference' }

function Get-IconPng([int]$size) {
    if ($size -eq 256) { return ,([IO.File]::ReadAllBytes($source)) }
    $visual = New-Object Windows.Media.DrawingVisual
    [Windows.Media.RenderOptions]::SetBitmapScalingMode($visual, 'HighQuality')
    $context = $visual.RenderOpen()
    $context.DrawImage($art, [Windows.Rect]::new(0,0,$size,$size))
    $context.Close()
    $target = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $target.Render($visual)
    $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($target))
    $stream = New-Object IO.MemoryStream
    try { $encoder.Save($stream); return ,$stream.ToArray() } finally { $stream.Dispose() }
}

$sizes = 16,20,24,32,40,48,64,96,128,256
$offset = 6 + 16 * $sizes.Count
$stream = New-Object IO.MemoryStream
$writer = [IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $frames = foreach ($size in $sizes) {
        $bytes = Get-IconPng $size
        $writer.Write([byte]($size % 256))
        $writer.Write([byte]($size % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$bytes.Length)
        $writer.Write([int]$offset)
        $offset += $bytes.Length
        ,$bytes
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
    [IO.File]::WriteAllBytes((Join-Path $root 'src\Solitaire.Wpf\Solitaire.ico'), $stream.ToArray())
} finally { $writer.Dispose() }

# Keep Store packaging inputs outside the installed Win32 payload.
$assets = [IO.Directory]::CreateDirectory((Join-Path $root 'publish\StoreAssets')).FullName
foreach ($scale in 100,125,150,200,400) {
    foreach ($name in 'Square44x44Logo','Square150x150Logo','StoreLogo') {
        $baseSize = @{Square44x44Logo=44;Square150x150Logo=150;StoreLogo=50}[$name]
        $pixels = [Math]::Floor($baseSize * $scale / 100 + 0.5)
        [IO.File]::WriteAllBytes("$assets\$name.scale-$scale.png", (Get-IconPng $pixels))
    }
}
foreach ($size in $sizes) {
    [IO.File]::WriteAllBytes("$assets\Square44x44Logo.targetsize-$size`_altform-unplated.png", (Get-IconPng $size))
}
