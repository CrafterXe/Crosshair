$ErrorActionPreference = 'Stop'

$destDir = Join-Path $env:LOCALAPPDATA 'Programs\CROSSHAIR'
$desktop = [Environment]::GetFolderPath('Desktop')

Get-Process -Name CROSSHAIR -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path -LiteralPath $runKey) {
    Remove-ItemProperty -Path $runKey -Name 'CROSSHAIR' -ErrorAction SilentlyContinue
}

foreach ($p in @((Join-Path $desktop 'CROSSHAIR.lnk'), (Join-Path ([Environment]::GetFolderPath('Programs')) 'CROSSHAIR.lnk'))) {
    if (Test-Path -LiteralPath $p) {
        Remove-Item -LiteralPath $p -Force
    }
}

if (Test-Path -LiteralPath $destDir) {
    Remove-Item -LiteralPath $destDir -Recurse -Force
}

Write-Output '已卸载 CROSSHAIR'
