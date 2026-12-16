param(
    [string]$OutDir = (Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts/installer-assets'),
    [string]$LogoPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'src/Currency.Desktop/Assets/icons/currency-256.png')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path -LiteralPath $LogoPath)) { throw "应用图标不存在：$LogoPath" }
if (-not (Test-Path -LiteralPath $OutDir)) { New-Item -ItemType Directory -Force -Path $OutDir | Out-Null }

# Inno Setup 6 现代向导左侧大图区域固定为 164:314，100% DPI 下为 202x386。
# 生成 2 倍尺寸（404x772）保证高分屏清晰；Logo 等比绘制，避免直接拉伸方形图标导致变形。
$width = 404
$height = 772
$canvas = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($canvas)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality

$rect = New-Object System.Drawing.Rectangle(0, 0, $width, $height)
$gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    $rect,
    [System.Drawing.Color]::FromArgb(0xFF, 0xD6, 0xE7, 0xFF),
    [System.Drawing.Color]::White,
    [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
$g.FillRectangle($gradient, $rect)

$logo = [System.Drawing.Image]::FromFile($LogoPath)
$logoSize = 192
$logoX = [int](($width - $logoSize) / 2)
$g.DrawImage($logo, $logoX, 180, $logoSize, $logoSize)

$font = New-Object System.Drawing.Font('Segoe UI', 36, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0xFF, 0x1B, 0x60, 0xD4))
$format = New-Object System.Drawing.StringFormat
$format.Alignment = [System.Drawing.StringAlignment]::Center
$textRect = New-Object System.Drawing.RectangleF(0, 404, $width, 60)
$g.DrawString('Currency', $font, $brush, $textRect, $format)

$outPath = Join-Path $OutDir 'wizard-image.png'
$canvas.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)

foreach ($disposable in $g, $canvas, $gradient, $logo, $font, $brush, $format) {
    $disposable.Dispose()
}

Write-Host "Installer wizard image written to $outPath (${width}x${height})"
