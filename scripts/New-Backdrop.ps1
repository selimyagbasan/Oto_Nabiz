<#
.SYNOPSIS
  Uygulama arka planı: kod ile çizilmiş tamirhane sahnesi, yoğun bulanıklaştırılmış ve soluklaştırılmış.
.DESCRIPTION
  Garaj kapısı, araç lifti üzerinde otomobil, alet panosu, lastik yığını ve tavan lambaları çizilir.
  Ardından görüntü küçültülüp büyütülerek (çok aşamalı) bulanıklaştırılır, renk doygunluğu düşürülür
  ve beyaz bir perdeyle açılır. Sonuç cam (frosted glass) kartların arkasında yalnızca sezilir.
.EXAMPLE
  ./scripts/New-Backdrop.ps1 -Out src/OtoNabiz.Desktop/Assets/workshop_bg.jpg
.NOTES
  Selim Yağbasan (250541111) — OtoNabız
#>
param([Parameter(Mandatory)][string]$Out)
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$W = 1920; $H = 1080
function C([string]$hex, [int]$a = 255) { $c = [System.Drawing.ColorTranslator]::FromHtml($hex); [System.Drawing.Color]::FromArgb($a, $c) }
function Brush($c) { New-Object System.Drawing.SolidBrush $c }
function RoundRect($g, $brush, [float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath; $d = $r * 2
  $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
  $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
  $p.CloseFigure(); $g.FillPath($brush, $p)
}

$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'

# Duvar ve zemin
$wall = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, 0, $W, 760), (C '#5B6470'), (C '#2E343C'), 90
$g.FillRectangle($wall, 0, 0, $W, 760)
$floor = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, 760, $W, 320), (C '#3A3F46'), (C '#1C1F23'), 90
$g.FillRectangle($floor, 0, 760, $W, 320)
$g.FillRectangle((Brush (C '#F2C14E' 180)), 0, 752, $W, 10)          # sarı güvenlik şeridi

# Garaj kapısı (sol) — yatay paneller, dışarıdan gelen ışık
$g.FillRectangle((Brush (C '#AEB8C4')), 60, 140, 520, 620)
for ($y = 150; $y -lt 760; $y += 52) { $g.FillRectangle((Brush (C '#7E8996')), 60, $y, 520, 6) }
$g.FillRectangle((Brush (C '#E8EEF4' 160)), 60, 140, 520, 40)

# Tavan lambaları
foreach ($x in 300, 900, 1500) { $g.FillRectangle((Brush (C '#FFFFFF' 235)), $x, 40, 320, 26) }

# Alet panosu (sağ üst) — delikli pano ve anahtar/pense siluetleri
$g.FillRectangle((Brush (C '#8B6F4E')), 1240, 180, 560, 300)
for ($x = 1260; $x -lt 1790; $x += 22) { for ($y = 196; $y -lt 470; $y += 22) { $g.FillEllipse((Brush (C '#5E4A33')), $x, $y, 5, 5) } }
$tool = Brush (C '#2B2F35')
for ($i = 0; $i -lt 9; $i++) { RoundRect $g $tool (1280 + $i * 34) 220 12 (110 + ($i % 3) * 30) 6 }
foreach ($x in 1620, 1700) { $g.FillEllipse($tool, $x, 220, 60, 60); $g.FillRectangle($tool, $x + 24, 270, 12, 150) }

# Takım dolabı (sağ alt, kırmızı)
RoundRect $g (Brush (C '#B3362B')) 1290 520 380 240 10
for ($y = 545; $y -lt 750; $y += 46) { $g.FillRectangle((Brush (C '#7E211A')), 1305, $y, 350, 5) }

# Lastik yığını
foreach ($k in 0..3) {
  $y = 820 - $k * 62
  $g.FillEllipse((Brush (C '#16181B')), 1720, $y, 170, 80)
  $g.FillEllipse((Brush (C '#3A3E44')), 1765, $y + 22, 80, 36)
}

# Araç lifti: iki direk ve kollar
$lift = Brush (C '#D9A31A')
$g.FillRectangle($lift, 650, 260, 46, 500); $g.FillRectangle($lift, 1150, 260, 46, 500)
$g.FillRectangle((Brush (C '#9C7612')), 696, 470, 454, 18)

# Liftteki otomobil (yan siluet)
$car = New-Object System.Drawing.Drawing2D.GraphicsPath
$car.AddBezier(700, 470, 700, 420, 760, 410, 820, 405)
$car.AddBezier(820, 405, 860, 340, 900, 330, 980, 330)
$car.AddBezier(980, 330, 1050, 330, 1080, 360, 1110, 402)
$car.AddBezier(1110, 402, 1160, 410, 1175, 430, 1175, 470)
$car.CloseFigure()
$g.FillPath((Brush (C '#1F4E79')), $car)
$g.FillPolygon((Brush (C '#BFD4E6' 200)), [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 845, 402), (New-Object System.Drawing.PointF 905, 345), (New-Object System.Drawing.PointF 1040, 345), (New-Object System.Drawing.PointF 1090, 402)))
foreach ($x in 760, 1050) { $g.FillEllipse((Brush (C '#111316')), $x, 440, 80, 80); $g.FillEllipse((Brush (C '#8A9099')), $x + 22, 462, 36, 36) }

# Zeminde yansıma
$refl = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 600, 780, 650, 200), (C '#FFFFFF' 40), (C '#FFFFFF' 0), 90
$g.FillRectangle($refl, 600, 780, 650, 200)
$g.Dispose()

# Bulanıklaştırma: küçült → büyüt (her adımda yumuşar)
function Resize($src, [int]$w, [int]$h) {
  $dst = New-Object System.Drawing.Bitmap $w, $h
  $gg = [System.Drawing.Graphics]::FromImage($dst); $gg.InterpolationMode = 'HighQualityBicubic'
  # Kenarlarda koyu şerit oluşmasın diye kenar pikselleri yansıtılarak örneklenir.
  $wrap = New-Object System.Drawing.Imaging.ImageAttributes; $wrap.SetWrapMode('TileFlipXY')
  $gg.DrawImage($src, (New-Object System.Drawing.Rectangle 0, 0, $w, $h), 0, 0, $src.Width, $src.Height, 'Pixel', $wrap)
  $gg.Dispose(); return $dst
}
$img = $bmp
foreach ($f in 8, 16, 32, 40, 40) { $small = Resize $img ([int]($W / $f)) ([int]($H / $f)); $img = Resize $small $W $H; $small.Dispose() }

# Doygunluğu azalt ve beyaz perdeyle aç (tamirhane yalnızca sezilsin)
$final = New-Object System.Drawing.Bitmap $W, $H
$gf = [System.Drawing.Graphics]::FromImage($final)
$cm = New-Object System.Drawing.Imaging.ColorMatrix
$s = 0.35; $lr = 0.3086 * (1 - $s); $lg = 0.6094 * (1 - $s); $lb = 0.0820 * (1 - $s)
$cm.Matrix00 = $lr + $s; $cm.Matrix01 = $lr; $cm.Matrix02 = $lr
$cm.Matrix10 = $lg; $cm.Matrix11 = $lg + $s; $cm.Matrix12 = $lg
$cm.Matrix20 = $lb; $cm.Matrix21 = $lb; $cm.Matrix22 = $lb + $s
$attr = New-Object System.Drawing.Imaging.ImageAttributes; $attr.SetColorMatrix($cm)
$gf.DrawImage($img, (New-Object System.Drawing.Rectangle 0, 0, $W, $H), 0, 0, $W, $H, 'Pixel', $attr)
$gf.FillRectangle((Brush (C '#EEF1F5' 105)), 0, 0, $W, $H)
$gf.Dispose()

$jpg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$ep = New-Object System.Drawing.Imaging.EncoderParameters 1
$ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 85L
$final.Save((Resolve-Path -LiteralPath (Split-Path $Out -Parent)).Path + '\' + (Split-Path $Out -Leaf), $jpg, $ep)
"ok"
