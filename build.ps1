# 使用 Windows 内置 .NET Framework 编译器构建单文件 exe
$ErrorActionPreference = 'Stop'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $csc)) {
    throw '未找到 .NET Framework 编译器 csc.exe'
}

$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$icon = Join-Path $root 'tools\icon.ico'
if (-not (Test-Path -LiteralPath $icon)) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\make-icon.ps1') -OutFile $icon
}

& $csc /nologo /target:winexe /platform:anycpu /optimize+ `
    "/win32icon:$icon" `
    "/out:$dist\CROSSHAIR.exe" `
    (Join-Path $root 'src\Crosshair.cs')

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码 $LASTEXITCODE"
}

Copy-Item -LiteralPath (Join-Path $root 'config.ini') -Destination $dist -Force

Write-Output "构建完成：$dist\CROSSHAIR.exe"
