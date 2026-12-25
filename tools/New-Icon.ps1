$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Drawing.Design -ErrorAction SilentlyContinue

$root = Split-Path $PSScriptRoot -Parent
$assets = Join-Path $root 'assets'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
$pngPath = Join-Path $assets 'DimTide.png'
$icoPath = Join-Path $assets 'DimTide.ico'

$bitmap = New-Object System.Drawing.Bitmap 256, 256
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.Clear([System.Drawing.Color]::Transparent)

$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$rect = New-Object System.Drawing.Rectangle 8, 8, 240, 240
$diameter = 58
$path.AddArc($rect.X, $rect.Y, $diameter, $diameter, 180, 90)
$path.AddArc($rect.Right - $diameter, $rect.Y, $diameter, $diameter, 270, 90)
$path.AddArc($rect.Right - $diameter, $rect.Bottom - $diameter, $diameter, $diameter, 0, 90)
$path.AddArc($rect.X, $rect.Bottom - $diameter, $diameter, $diameter, 90, 90)
$path.CloseFigure()
$background = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 12, 17, 23))
$graphics.FillPath($background, $path)

$glow = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(25, 166, 239, 207)), 25
$glow.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$glow.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawArc($glow, 45, 45, 166, 166, -90, 294)
$track = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 35, 53, 56)), 13
$graphics.DrawEllipse($track, 45, 45, 166, 166)
$accent = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 166, 239, 207)), 13
$accent.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$accent.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawArc($accent, 45, 45, 166, 166, -90, 294)

$moon = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 232, 246, 239))
$graphics.FillEllipse($moon, 92, 91, 72, 72)
$cutout = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 12, 17, 23))
$graphics.FillEllipse($cutout, 118, 77, 67, 67)
$dot = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 112, 169, 255))
$graphics.FillEllipse($dot, 188, 153, 18, 18)

$bitmap.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$memory = New-Object System.IO.MemoryStream
$bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $memory.ToArray()

$file = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter $file
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]1)
$writer.Write([byte]0)
$writer.Write([byte]0)
$writer.Write([byte]0)
$writer.Write([byte]0)
$writer.Write([uint16]1)
$writer.Write([uint16]32)
$writer.Write([uint32]$pngBytes.Length)
$writer.Write([uint32]22)
$writer.Write($pngBytes)
$writer.Dispose()
$memory.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
$path.Dispose()
$background.Dispose()
$glow.Dispose()
$track.Dispose()
$accent.Dispose()
$moon.Dispose()
$cutout.Dispose()
$dot.Dispose()

Write-Host "Icon created: $icoPath"
