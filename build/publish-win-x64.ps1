param(
    [string]$Version,
    [switch]$SkipZip
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/Currency.Desktop/Currency.Desktop.csproj'

if (-not $Version) {
    $Version = (dotnet msbuild $project -getProperty:Version -nologo | Select-Object -Last 1).Trim()
}
if (-not $Version) { throw '无法从 Directory.Build.props 读取版本号。' }

$staging = Join-Path $root "artifacts/Currency-win-x64-$Version"
$zip = "$staging.zip"
foreach ($path in $staging, $zip) {
    if (Test-Path -LiteralPath $path) { Remove-Item -Recurse -Force -LiteralPath $path }
}

# 不裁剪：Semi 和 Ursa 与程序集裁剪的兼容性没有验证过。
# ReadyToRun 把 IL 预编译成原生代码，启动时间从 2.2~2.8 秒降到 1.4 秒。
# 原生库（Skia、HarfBuzz）随包分发而不是每次启动时解压，解压要多花 0.5~1 秒。
dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:Version=$Version `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=false `
    -p:PublishTrimmed=false `
    -p:PublishReadyToRun=true `
    -o $staging

Copy-Item -LiteralPath (Join-Path $root 'build/README.txt'), (Join-Path $root 'build/THIRD-PARTY-NOTICES.txt'), (Join-Path $root 'build/PRIVACY.txt') -Destination $staging

# 调试符号不入包：Skia 和 HarfBuzz 的 pdb 加起来有 100 MB，对使用者没有价值。
# 需要分析崩溃时，用同样参数再发布一份到别处即可。
Get-ChildItem -LiteralPath $staging -Filter *.pdb -File | Remove-Item -Force

if (-not $SkipZip) {
    Compress-Archive -Path "$staging/*" -DestinationPath $zip
    Write-Host "已生成 $zip"
}
