<#
.SYNOPSIS
  OtoNabız uygulama simgesini üretir: lacivert yuvarlak kare, beyaz dişli, turuncu nabız çizgisi.
.DESCRIPTION
  16, 24, 32, 48, 64, 128 ve 256 piksellik görüntüleri çizip tek bir otonabiz.ico dosyasında birleştirir.
  16/24 px'de dişli yerine sade halka kullanılır, böylece küçük boyutta da okunur.
  Ayrıca icon-256.png ve preview.png (açık/koyu zeminde önizleme) üretir.
.EXAMPLE
  ./scripts/New-AppIcon.ps1 -OutDir assets
.NOTES
  Selim Yağbasan (250541111) — OtoNabız
#>
param([string]$OutDir)
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

function New-RoundRect([float]$x,[float]$y,[float]$w,[float]$h,[float]$r) {
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $d = $r*2
  $p.AddArc($x,$y,$d,$d,180,90); $p.AddArc($x+$w-$d,$y,$d,$d,270,90)
  $p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90); $p.AddArc($x,$y+$h-$d,$d,$d,90,90)
  $p.CloseFigure(); return $p
}

function New-GearPath([float]$cx,[float]$cy,[float]$outer,[float]$inner,[int]$teeth) {
  $pts = New-Object System.Collections.Generic.List[System.Drawing.PointF]
  $T = [Math]::PI*2/$teeth
  for ($k=0; $k -lt $teeth; $k++) {
    $a = $k*$T - [Math]::PI/2
    foreach ($pair in @(@($inner,-0.30),@($outer,-0.16),@($outer,0.16),@($inner,0.30))) {
      $r=$pair[0]; $ang=$a+$pair[1]*$T
      $pts.Add((New-Object System.Drawing.PointF ([float]($cx+$r*[Math]::Cos($ang))), ([float]($cy+$r*[Math]::Sin($ang)))))
    }
    # dişler arası taban yayı
    for ($j=1; $j -le 3; $j++) {
      $ang = $a + (0.30 + 0.40*$j/4)*$T
      $pts.Add((New-Object System.Drawing.PointF ([float]($cx+$inner*[Math]::Cos($ang))), ([float]($cy+$inner*[Math]::Sin($ang)))))
    }
  }
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $p.AddPolygon($pts.ToArray()); return $p
}

function Draw-Icon([int]$S) {
  $bmp = New-Object System.Drawing.Bitmap $S,$S,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.Clear([System.Drawing.Color]::Transparent)
  $small = $S -le 24
  $m = if ($small) { 0 } else { $S*0.04 }
  $tile = New-RoundRect $m $m ($S-2*$m) ($S-2*$m) ($S*0.22)
  $rect = New-Object System.Drawing.RectangleF $m,$m,($S-2*$m),($S-2*$m)
  $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.ColorTranslator]::FromHtml('#1E3A5F')), ([System.Drawing.ColorTranslator]::FromHtml('#06152A')), 90
  $g.FillPath($bg, $tile)
  if (-not $small) {
    # ince üst parlama
    $hl = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(60,255,255,255)), ([float]([Math]::Max(1,$S/128)))
    $g.DrawPath($hl, (New-RoundRect ($m+$S*0.01) ($m+$S*0.01) ($S-2*$m-$S*0.02) ($S-2*$m-$S*0.02) ($S*0.21)))
  }
  $cx=$S/2; $cy=$S/2
  $white = [System.Drawing.Color]::White
  $orange = [System.Drawing.ColorTranslator]::FromHtml('#FF8A3D')
  if ($small) {
    # 16/24 px: sade halka (dişsiz) + kalın nabız
    $ring = New-Object System.Drawing.Pen $white, ([float]($S*0.11))
    $r = $S*0.30
    $g.DrawEllipse($ring, [float]($cx-$r), [float]($cy-$r), [float](2*$r), [float](2*$r))
    $pw = [float]($S*0.13)
  } else {
    $teeth = if ($S -le 48) { 8 } else { 10 }
    $gear = New-GearPath $cx $cy ($S*0.37) ($S*0.30) $teeth
    $hole = New-Object System.Drawing.Drawing2D.GraphicsPath
    $hr = $S*0.20
    $hole.AddEllipse([float]($cx-$hr), [float]($cy-$hr), [float](2*$hr), [float](2*$hr))
    $region = New-Object System.Drawing.Region $gear
    $region.Exclude($hole)
    $g.FillRegion((New-Object System.Drawing.SolidBrush $white), $region)
    $pw = [float]([Math]::Max(2,$S*0.048))
  }
  # nabız çizgisi: soldan sağa, dişlinin ortasından geçer
  $y = $cy
  $pts = @(
    @(0.12,0), @(0.36,0), @(0.43,-0.17), @(0.53,0.20), @(0.60,-0.08), @(0.65,0), @(0.88,0)
  ) | ForEach-Object { New-Object System.Drawing.PointF ([float]($S*$_[0])), ([float]($y + $S*$_[1])) }
  if (-not $small) {
    $shadow = New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml('#0B1E36')), ([float]($pw*1.9))
    $shadow.LineJoin='Round'; $shadow.StartCap='Round'; $shadow.EndCap='Round'
    $g.DrawLines($shadow, [System.Drawing.PointF[]]$pts)
  }
  $pen = New-Object System.Drawing.Pen $orange, $pw
  $pen.LineJoin='Round'; $pen.StartCap='Round'; $pen.EndCap='Round'
  $g.DrawLines($pen, [System.Drawing.PointF[]]$pts)
  $g.Dispose()
  return $bmp
}

$sizes = 16,24,32,48,64,128,256
$pngs = @()
foreach ($s in $sizes) {
  $b = Draw-Icon $s
  $ms = New-Object System.IO.MemoryStream
  $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
  if ($s -eq 256) { $b.Save((Join-Path $OutDir 'icon-256.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
  $b.Dispose()
  $pngs += ,($ms.ToArray())
}
# ICO dosyası (PNG sıkıştırmalı girdiler, Windows Vista+)
$ico = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $ico
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16*$sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
  $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
  $w.Write([UInt16]1); $w.Write([UInt16]32); $w.Write([UInt32]$pngs[$i].Length); $w.Write([UInt32]$offset)
  $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Flush()
[IO.File]::WriteAllBytes((Join-Path $OutDir 'otonabiz.ico'), $ico.ToArray())

# önizleme: tüm boyutlar yan yana, açık ve koyu zeminde
$prev = New-Object System.Drawing.Bitmap 760,600
$g = [System.Drawing.Graphics]::FromImage($prev)
$g.Clear([System.Drawing.Color]::FromArgb(243,243,243))
$g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(32,32,32))), 0, 300, 760, 300)
$x = 16
foreach ($s in $sizes) {
  $b = Draw-Icon $s
  $g.DrawImage($b, $x, [int](150 - $s/2)); $g.DrawImage($b, $x, [int](450 - $s/2))
  $b.Dispose(); $x += [Math]::Max($s, 16) + 18
}
$g.Dispose(); $prev.Save((Join-Path $OutDir 'preview.png'), [System.Drawing.Imaging.ImageFormat]::Png)
"ok"
