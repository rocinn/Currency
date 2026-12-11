param(
    [string]$OutPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'src/Currency.Desktop/Assets/currency.ico'),
    [string]$PngDir = (Join-Path (Split-Path -Parent $PSScriptRoot) 'src/Currency.Desktop/Assets/icons')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

# 覆盖 Windows 标题栏和任务栏在各档 DPI 下的实际像素需求：
# 标题栏 16@100%、20@125%、24@150%；任务栏 24@100%、32@125%、36@150%（取 32/40）、48@200%。
$sizes = 256, 128, 64, 48, 40, 32, 24, 20, 16

function Save-IconPng([int]$size, [string]$pngPath) {
    # 8 倍超采样：直接画 16px 圆角锯齿明显，放大画再用高质量三次卷积缩小会平滑很多
    $scale = 8
    $big = $size * $scale

    $hi = New-Object System.Drawing.Bitmap($big, $big)
    $g = [System.Drawing.Graphics]::FromImage($hi)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $radius = [int]($big * 0.23)
    $diameter = $radius * 2
    $shape = New-Object System.Drawing.Drawing2D.GraphicsPath
    $shape.AddArc(0, 0, $diameter, $diameter, 180, 90)
    $shape.AddArc($big - 1 - $diameter, 0, $diameter, $diameter, 270, 90)
    $shape.AddArc($big - 1 - $diameter, $big - 1 - $diameter, $diameter, $diameter, 0, 90)
    $shape.AddArc(0, $big - 1 - $diameter, $diameter, $diameter, 90, 90)
    $shape.CloseFigure()

    $rect = New-Object System.Drawing.Rectangle(0, 0, $big, $big)
    $gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rect,
        [System.Drawing.Color]::FromArgb(0xFF, 0x4C, 0x9A, 0xFF),
        [System.Drawing.Color]::FromArgb(0xFF, 0x1B, 0x60, 0xD4),
        [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $g.FillPath($gradient, $shape)

    # 小尺寸下字母略放大一点，缩小后更清晰
    $fontRatio = if ($size -le 24) { 0.64 } else { 0.62 }
    $font = New-Object System.Drawing.Font('Segoe UI', [single]($big * $fontRatio), [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $layout = New-Object System.Drawing.RectangleF(0, [single](-$big * 0.02), $big, $big)
    $g.DrawString('C', $font, $white, $layout, $format)
    $g.Dispose()

    $final = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $fg = [System.Drawing.Graphics]::FromImage($final)
    $fg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $fg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $fg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $fg.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $fg.DrawImage($hi, 0, 0, $size, $size)
    $fg.Dispose()

    $final.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)

    foreach ($disposable in $hi, $final, $font, $white, $gradient, $shape, $format) {
        $disposable.Dispose()
    }
}

$directory = Split-Path -Parent $OutPath
if (-not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Force -Path $directory | Out-Null }
if (-not (Test-Path -LiteralPath $PngDir)) { New-Item -ItemType Directory -Force -Path $PngDir | Out-Null }

$pngFiles = @{}
foreach ($size in $sizes) {
    $pngPath = Join-Path $PngDir "currency-$size.png"
    Save-IconPng $size $pngPath
    $pngFiles[$size] = [System.IO.File]::ReadAllBytes($pngPath)
}

$writer = New-Object System.IO.BinaryWriter([System.IO.File]::Create($OutPath))
try {
    $writer.Write([uint16]0)                  # 保留字段
    $writer.Write([uint16]1)                  # 类型：图标
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $side = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
        $writer.Write([byte]$side)            # 宽
        $writer.Write([byte]$side)            # 高
        $writer.Write([byte]0)                # 颜色数
        $writer.Write([byte]0)                # 保留
        $writer.Write([uint16]1)              # 色彩平面
        $writer.Write([uint16]32)             # 每像素位数
        $writer.Write([uint32]$pngFiles[$sizes[$i]].Length)
        $writer.Write([uint32]$offset)
        $offset += $pngFiles[$sizes[$i]].Length
    }
    foreach ($size in $sizes) { $writer.Write($pngFiles[$size]) }
}
finally {
    $writer.Flush()
    $writer.Dispose()
}

Write-Host "Icon written to $OutPath ($($sizes.Count) sizes: $($sizes -join ', '))"
Write-Host "Per-size PNGs written to $PngDir"
