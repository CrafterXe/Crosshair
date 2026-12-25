param(
    [switch]$Autostart
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$srcExe = Join-Path $root 'dist\CROSSHAIR.exe'
if (-not (Test-Path -LiteralPath $srcExe)) {
    throw "未找到 $srcExe，请先运行 build.ps1 构建"
}

$destDir = Join-Path $env:LOCALAPPDATA 'Programs\CROSSHAIR'
New-Item -ItemType Directory -Force -Path $destDir | Out-Null

# 若程序正在运行则先结束，避免文件占用
Get-Process -Name CROSSHAIR -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

Copy-Item -LiteralPath $srcExe -Destination $destDir -Force
$srcCfg = Join-Path $root 'dist\config.ini'
$dstCfg = Join-Path $destDir 'config.ini'
if (-not (Test-Path -LiteralPath $dstCfg)) {
    Copy-Item -LiteralPath $srcCfg -Destination $dstCfg -Force
}

$exePath = Join-Path $destDir 'CROSSHAIR.exe'
$shell = New-Object -ComObject WScript.Shell

$desktop = [Environment]::GetFolderPath('Desktop')
$startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'CROSSHAIR.lnk'

foreach ($lnkPath in @((Join-Path $desktop 'CROSSHAIR.lnk'), $startMenu)) {
    $lnk = $shell.CreateShortcut($lnkPath)
    $lnk.TargetPath = $exePath
    $lnk.WorkingDirectory = $destDir
    $lnk.IconLocation = "$exePath,0"
    $lnk.Description = 'CROSSHAIR 屏幕中心十字准星'
    $lnk.Save()
}

if ($Autostart) {
    $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    if (-not (Test-Path -LiteralPath $runKey)) {
        New-Item -Path $runKey -Force | Out-Null
    }
    Set-ItemProperty -Path $runKey -Name 'CROSSHAIR' -Value ('"' + $exePath + '"')
    Write-Output '已设置开机自启'
}

Write-Output "安装完成：$destDir"
Write-Output '桌面与开始菜单快捷方式已创建（CROSSHAIR）'
Write-Output '使用：Ctrl+O 显示/隐藏；托盘图标左键开关、右键菜单'
