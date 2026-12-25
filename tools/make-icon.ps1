param(
    [string]$OutFile = (Join-Path $PSScriptRoot 'icon.ico')
)

Add-Type -AssemblyName System.Drawing

$size = 32
$bmp = New-Object System.Drawing.Bitmap $size, $size
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
$g.Clear([System.Drawing.Color]::Transparent)

$c = $size / 2

# 先画白色描边，再叠黑色，保证深色/浅色背景下都可见
$whitePen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 7
$blackPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::Black), 3

$g.DrawLine($whitePen, 3, $c, $size - 4, $c)
$g.DrawLine($whitePen, $c, 3, $c, $size - 4)
$g.DrawLine($blackPen, 3, $c, $size - 4, $c)
$g.DrawLine($blackPen, $c, 3, $c, $size - 4)

$g.Dispose()

$hIcon = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($hIcon)
$fs = [System.IO.File]::Create($OutFile)
$icon.Save($fs)
$fs.Close()

$bmp.Dispose()
Write-Output "图标已生成：$OutFile"
