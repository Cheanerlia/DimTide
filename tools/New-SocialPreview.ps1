$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$textJson = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'social-text.json'), [System.Text.Encoding]::UTF8)
$text = $textJson | ConvertFrom-Json
$canvas = New-Object System.Drawing.Bitmap 1280, 640
$g = [System.Drawing.Graphics]::FromImage($canvas)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
$g.Clear([System.Drawing.Color]::FromArgb(9, 14, 20))

$mint = [System.Drawing.Color]::FromArgb(166, 239, 207)
$white = [System.Drawing.Color]::FromArgb(232, 239, 237)
$muted = [System.Drawing.Color]::FromArgb(139, 157, 153)
$blue = [System.Drawing.Color]::FromArgb(112, 169, 255)
$brushMint = New-Object System.Drawing.SolidBrush $mint
$brushWhite = New-Object System.Drawing.SolidBrush $white
$brushMuted = New-Object System.Drawing.SolidBrush $muted
$brushBlue = New-Object System.Drawing.SolidBrush $blue

$logo = [System.Drawing.Image]::FromFile((Join-Path $root 'assets\DimTide.png'))
$preview = [System.Drawing.Image]::FromFile((Join-Path $root 'assets\preview.png'))
$miniPreview = [System.Drawing.Image]::FromFile((Join-Path $root 'assets\mini-preview.png'))
$g.DrawImage($logo, 72, 64, 94, 94)
$g.DrawImage($preview, 866, 30, 316, 573)
$g.DrawImage($miniPreview, 916, 520, 244, 76)

$titleFont = New-Object System.Drawing.Font('Microsoft YaHei UI', 42, [System.Drawing.FontStyle]::Bold)
$englishFont = New-Object System.Drawing.Font('Bahnschrift', 25, [System.Drawing.FontStyle]::Regular)
$taglineFont = New-Object System.Drawing.Font('Microsoft YaHei UI', 22, [System.Drawing.FontStyle]::Regular)
$bodyFont = New-Object System.Drawing.Font('Microsoft YaHei UI', 16, [System.Drawing.FontStyle]::Regular)
$badgeFont = New-Object System.Drawing.Font('Bahnschrift', 14, [System.Drawing.FontStyle]::Bold)

$g.DrawString($text.title, $titleFont, $brushWhite, 184, 67)
$g.DrawString('DIMTIDE', $englishFont, $brushMint, 188, 130)
$g.DrawString($text.tagline, $taglineFont, $brushWhite, 72, 218)
$g.DrawString($text.subtitle, $bodyFont, $brushMuted, 74, 282)
$g.DrawString($text.system, $bodyFont, $brushMuted, 74, 321)

$g.FillEllipse($brushMint, 78, 397, 9, 9)
$g.DrawString($text.feature1, $bodyFont, $brushWhite, 103, 383)
$g.FillEllipse($brushBlue, 78, 446, 9, 9)
$g.DrawString($text.feature2, $bodyFont, $brushWhite, 103, 432)

$badgeBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(28, 166, 239, 207))
$badgePen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 166, 239, 207)), 1
$badgeRect = New-Object System.Drawing.Rectangle 73, 518, 334, 48
$g.FillRectangle($badgeBrush, $badgeRect)
$g.DrawRectangle($badgePen, $badgeRect)
$g.DrawString($text.badge, $badgeFont, $brushMint, 93, 530)

$target = Join-Path $root 'assets\social-preview.png'
$canvas.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)

$logo.Dispose()
$preview.Dispose()
$miniPreview.Dispose()
$canvas.Dispose()
$g.Dispose()
$brushMint.Dispose()
$brushWhite.Dispose()
$brushMuted.Dispose()
$brushBlue.Dispose()
$titleFont.Dispose()
$englishFont.Dispose()
$taglineFont.Dispose()
$bodyFont.Dispose()
$badgeFont.Dispose()
$badgeBrush.Dispose()
$badgePen.Dispose()
Write-Host "Social preview created: $target"
