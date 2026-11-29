# 编译「墨记」为可直接运行的单文件 Windows 程序。
# 无需安装 .NET SDK，使用 Windows 自带的 .NET Framework 4.x C# 编译器。

param(
    [string]$OutputDir = "dist"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if ([string]::IsNullOrEmpty($root)) { $root = (Get-Location).Path }
Set-Location $root

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework 4.x 的 csc.exe。"
}

$src = Join-Path $root "src"
$assets = Join-Path $root "assets"
$tools = Join-Path $root "tools"
$outDir = Join-Path $root $OutputDir
$manifest = Join-Path $root "app.manifest"
$icon = Join-Path $assets "icon.ico"
$exe = Join-Path $outDir "Moji.exe"

New-Item -ItemType Directory -Force -Path $outDir | Out-Null
New-Item -ItemType Directory -Force -Path $assets | Out-Null

# 如果图标缺失，先用同目录的 IconMaker 生成一个多尺寸 ico。
if (-not (Test-Path $icon)) {
    $iconMakerSource = Join-Path $tools "IconMaker.cs"
    if (Test-Path $iconMakerSource) {
        $iconMakerExe = Join-Path $tools "IconMaker.exe"
        Write-Host "生成应用图标..."
        & $csc /nologo /target:exe /codepage:65001 /out:$iconMakerExe /reference:System.dll /reference:System.Drawing.dll $iconMakerSource
        if ($LASTEXITCODE -ne 0) { throw "图标生成器编译失败。" }
        & $iconMakerExe
        if ($LASTEXITCODE -ne 0) { throw "图标生成失败。" }
    }
}
if (-not (Test-Path $icon)) {
    throw "缺少 assets\icon.ico，且无法自动生成。"
}

$sources = @(Get-ChildItem -Path $src -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw "src 目录中没有 C# 源文件。" }

Write-Host ("使用编译器：" + $csc)
Write-Host ("源文件：" + $sources.Count + " 个")
Write-Host "正在编译..."

$arguments = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/langversion:5",
    "/codepage:65001",
    "/utf8output",
    "/optimize+",
    "/win32icon:$icon",
    "/win32manifest:$manifest",
    "/out:$exe",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Xml.dll"
) + $sources

& $csc $arguments
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码 $LASTEXITCODE"
}

# 同时提供中文文件名，方便直接双击。
$chineseExe = Join-Path $outDir "墨记.exe"
Copy-Item -LiteralPath $exe -Destination $chineseExe -Force
Copy-Item -LiteralPath (Join-Path $root "README.txt") -Destination (Join-Path $outDir "使用说明.txt") -Force

$exeFile = Get-Item $exe
$sizeKb = [math]::Round($exeFile.Length / 1KB, 1)
$info = @()
$info += "墨记 · Moji"
$info += "构建时间：" + (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
$info += "编译器：" + $csc
$info += "文件大小：$sizeKb KB"
$info += "SHA256：" + (Get-FileHash -Algorithm SHA256 $exe).Hash
$info | Set-Content -Path (Join-Path $outDir "build-info.txt") -Encoding UTF8

Write-Host ""
Write-Host ("编译完成：" + $exe)
Write-Host ("中文副本：" + $chineseExe)
Write-Host ("大小：$sizeKb KB")
