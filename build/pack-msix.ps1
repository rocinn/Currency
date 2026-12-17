param(
    # 版本号，如 1.0.0（三段式）；MSIX 清单要求四段，脚本自动补 .0
    [Parameter(Mandatory = $true)][string]$Version,
    # 发布产物目录，即 build/publish-win-x64.ps1 -SkipZip 的输出目录
    [Parameter(Mandatory = $true)][string]$InputDir,
    # Partner Center 分配的包标识名（应用 → 概览 → 包标识 → Package/Identity/Name）
    [Parameter(Mandatory = $true)][string]$IdentityName,
    # Partner Center 分配的发布者（Package/Identity/Publisher），形如 CN=xxxxxxxx-...
    [Parameter(Mandatory = $true)][string]$Publisher,
    # 商店页面展示的发布者名称
    [string]$PublisherDisplayName = 'rocin',
    # 应用显示名，必须与 Partner Center 已保留的应用名完全一致，否则上传校验失败
    [string]$DisplayName = 'Currency 汇率助手',
    # makeappx.exe 路径；不传则在本机 Windows SDK 安装目录里找最新版
    [string]$MakeAppx,
    # 输出目录
    [string]$OutputDir
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDir) { $OutputDir = Join-Path $root 'artifacts/store/win-x64' }
if (-not $PublisherDisplayName) { $PublisherDisplayName = 'rocin' }

if (-not (Test-Path -LiteralPath (Join-Path $InputDir 'Currency.exe'))) {
    throw "InputDir 里没有 Currency.exe：$InputDir。请先运行 build/publish-win-x64.ps1 -SkipZip。"
}

# 清单版本必须四段且每段为 0~65535 的整数
$segments = $Version.Split('.')
if ($segments.Count -lt 1 -or $segments.Count -gt 3) { throw "版本号只支持 1~3 段（如 1.0.0），实际：$Version" }
foreach ($segment in $segments) {
    $number = 0
    if (-not [int]::TryParse($segment, [ref]$number) -or $number -gt 65535) {
        throw "版本号每段必须是 0~65535 的整数，实际：$Version"
    }
}
$msixVersion = ((@($segments) + @('0', '0', '0'))[0..3]) -join '.'

if ($Publisher -notlike 'CN=*') {
    throw "Publisher 必须是 Partner Center 分配的 CN=... 形式，实际：$Publisher"
}

if (-not $MakeAppx) {
    $kitRoot = 'C:\Program Files (x86)\Windows Kits\10\bin'
    if (Test-Path -LiteralPath $kitRoot) {
        $MakeAppx = Get-ChildItem -LiteralPath $kitRoot -Directory |
            Where-Object { $parsed = $null; [version]::TryParse($_.Name, [ref]$parsed) } |
            Sort-Object { [version]$_.Name } -Descending |
            ForEach-Object { Join-Path $_.FullName 'x64/makeappx.exe' } |
            Where-Object { Test-Path -LiteralPath $_ } |
            Select-Object -First 1
    }
}
if (-not ($MakeAppx -and (Test-Path -LiteralPath $MakeAppx))) {
    throw '找不到 makeappx.exe（Windows SDK）。GitHub runner 自带；本机请安装 Windows SDK 或用 -MakeAppx 指定路径。'
}

# 从应用图标源图缩放出清单要求的各尺寸 Logo（同 make-icon.ps1 的做法，高质量三次卷积）
Add-Type -AssemblyName System.Drawing
$sourceIcon = Join-Path $root 'src/Currency.Desktop/Assets/icons/currency-256.png'
if (-not (Test-Path -LiteralPath $sourceIcon)) { throw "找不到图标源图：$sourceIcon" }

function Resize-Png([string]$source, [int]$size, [string]$destination) {
    $from = [System.Drawing.Image]::FromFile($source)
    try {
        $to = New-Object System.Drawing.Bitmap($size, $size)
        $g = [System.Drawing.Graphics]::FromImage($to)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.DrawImage($from, (New-Object System.Drawing.Rectangle(0, 0, $size, $size)))
        $g.Dispose()
        $to.Save($destination, [System.Drawing.Imaging.ImageFormat]::Png)
        $to.Dispose()
    }
    finally { $from.Dispose() }
}

function Escape-Xml([string]$text) { [System.Security.SecurityElement]::Escape($text) }

$staging = Join-Path $OutputDir 'pkg'
$assetsDir = Join-Path $staging 'Assets'
# 包名遵循 Name_版本_架构 约定，架构与清单 ProcessorArchitecture 保持一致
$msixName = "$($IdentityName)_$($msixVersion)_x64.msix"
$msixPath = Join-Path $OutputDir $msixName
$uploadPath = Join-Path $OutputDir "$($IdentityName)_$($msixVersion)_x64.msixupload"

foreach ($path in $staging, $msixPath, $uploadPath) {
    if (Test-Path -LiteralPath $path) { Remove-Item -Recurse -Force -LiteralPath $path }
}

# 包根目录放应用本体，Assets 放清单图标
New-Item -ItemType Directory -Path $staging, $assetsDir -Force | Out-Null
Copy-Item -Path (Join-Path $InputDir '*') -Destination $staging -Recurse -Force

# 磁贴与商店 Logo：基图各一份；44x44 补任务栏 targetsize 档与不带底板（unplated）变体
$manifestAssets = @(
    @{ Name = 'StoreLogo.png'; Size = 50 },
    @{ Name = 'Square150x150Logo.png'; Size = 150 },
    @{ Name = 'Square44x44Logo.png'; Size = 44 }
)
foreach ($target in (16, 20, 24, 32, 48, 256)) {
    $manifestAssets += @{ Name = "Square44x44Logo.targetsize-$target.png"; Size = $target }
    $manifestAssets += @{ Name = "Square44x44Logo.targetsize-$($target)_altform-unplated.png"; Size = $target }
}
foreach ($asset in $manifestAssets) {
    Resize-Png $sourceIcon $asset.Size (Join-Path $assetsDir $asset.Name)
}

# Win32 全信任应用：runFullTrust + Windows.FullTrustApplication，本体在包根目录
$manifest = @"
<?xml version="1.0" encoding="utf-8"?>
<Package
    xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
    xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
    xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
    IgnorableNamespaces="uap rescap">

  <Identity Name="$(Escape-Xml $IdentityName)" Publisher="$(Escape-Xml $Publisher)" Version="$msixVersion" ProcessorArchitecture="x64" />

  <Properties>
    <DisplayName>$(Escape-Xml $DisplayName)</DisplayName>
    <PublisherDisplayName>$(Escape-Xml $PublisherDisplayName)</PublisherDisplayName>
    <Logo>Assets\StoreLogo.png</Logo>
  </Properties>

  <Dependencies>
    <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.17763.0" MaxVersionTested="10.0.26100.0" />
  </Dependencies>

  <Resources>
    <Resource Language="en" />
    <Resource Language="zh-Hans" />
  </Resources>

  <Applications>
    <Application Id="Currency" Executable="Currency.exe" EntryPoint="Windows.FullTrustApplication">
      <uap:VisualElements
          DisplayName="$(Escape-Xml $DisplayName)"
          Description="Desktop currency converter with live exchange rates"
          BackgroundColor="transparent"
          Square150x150Logo="Assets\Square150x150Logo.png"
          Square44x44Logo="Assets\Square44x44Logo.png" />
    </Application>
  </Applications>

  <Capabilities>
    <rescap:Capability Name="runFullTrust" />
  </Capabilities>
</Package>
"@
$manifestPath = Join-Path $staging 'AppxManifest.xml'
# 无 BOM 的 UTF-8，makeappx 对带 BOM 的清单也接受，但无 BOM 最稳
[System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))

& $MakeAppx pack /o /d $staging /p $msixPath | Out-Host
if ($LASTEXITCODE -ne 0) { throw "makeappx 打包失败，退出码 $LASTEXITCODE。" }

# .msixupload 是商店上传格式：一个 zip，内含 .msix；商店认证通过后由 Store 重新签名，本地无需签名
# Compress-Archive 会给非 .zip 扩展名自动追加 .zip，先压成 .zip 再改名
$tempZip = Join-Path $OutputDir "$msixName.zip"
Compress-Archive -Path $msixPath -DestinationPath $tempZip -CompressionLevel Optimal
Move-Item -LiteralPath $tempZip -Destination $uploadPath -Force
Remove-Item -Recurse -Force -LiteralPath $staging

foreach ($path in $msixPath, $uploadPath) {
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    Set-Content -LiteralPath "$path.sha256" -Value $hash -Encoding ascii
    Write-Host "已生成 $path"
    Write-Host "  SHA256 $hash"
}
Write-Host ""
Write-Host "清单身份：Name=$IdentityName Publisher=$Publisher Version=$msixVersion"
Write-Host '上传 Partner Center 前，请核对商店身份与此一致（应用 → 概览 → 包标识）。'
