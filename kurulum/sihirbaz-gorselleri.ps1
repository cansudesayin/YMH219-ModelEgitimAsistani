# Kurulum sihirbazının görsellerini uygulama simgesinden (uygulama.ico) üretir.
# Kullanım: powershell -File sihirbaz-gorselleri.ps1 -Ico ..\ModelEgitimAsistani\Resources\Images\uygulama.ico -Hedef .
param([string]$Ico, [string]$Hedef)
Add-Type -AssemblyName System.Drawing
$vurgu = [System.Drawing.Color]::FromArgb(0, 103, 192)
# .ico içindeki en büyük katman (256 px, PNG sıkıştırmalı) doğrudan okunur
$b = [System.IO.File]::ReadAllBytes($Ico); $adet = [BitConverter]::ToUInt16($b,4); $enIyi=-1; $enBoy=0
for ($i=0; $i -lt $adet; $i++) { $o=6+16*$i; $w=$b[$o]; if ($w -eq 0) { $w=256 }; if ($w -gt $enBoy) { $enBoy=$w; $enIyi=$o } }
$uz=[BitConverter]::ToInt32($b,$enIyi+8); $ofs=[BitConverter]::ToInt32($b,$enIyi+12)
$ms = New-Object System.IO.MemoryStream(,$b[$ofs..($ofs+$uz-1)])
$logo = New-Object System.Drawing.Bitmap($ms)
"logo: $($logo.Width)x$($logo.Height)"
function Kaydet($bmp, $ad) { $bmp.Save((Join-Path $Hedef $ad), [System.Drawing.Imaging.ImageFormat]::Bmp); $bmp.Dispose() }
# Sol panel (Hoş geldiniz / Bitti sayfaları): mavi zemin, ortada logo, altında açık eğimli şerit
foreach ($o in @(@(164,314,'sihirbaz-buyuk.bmp'), @(410,785,'sihirbaz-buyuk-250.bmp'))) {
  $w=$o[0]; $h=$o[1]; $bmp = New-Object System.Drawing.Bitmap($w,$h, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $g=[System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode='AntiAlias'; $g.InterpolationMode='HighQualityBicubic'
  $g.Clear($vurgu)
  $acik = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(40,255,255,255))
  $g.FillPolygon($acik, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF(0,($h*0.92))), (New-Object System.Drawing.PointF($w,($h*0.80))), (New-Object System.Drawing.PointF($w,$h)), (New-Object System.Drawing.PointF(0,$h))))
  $s=[int]($w*0.62); $x=[int](($w-$s)/2); $y=[int]($h*0.24)
  $beyaz = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
  # Logonun arkasında yarı saydam yuvarlak kart (logo da yuvarlak köşeli kare)
  $p=[int]($s*0.09); $r=[int]($s*0.30); $kx=$x-$p; $ky=$y-$p; $kb=$s+2*$p
  $yol = New-Object System.Drawing.Drawing2D.GraphicsPath
  $yol.AddArc($kx,$ky,$r,$r,180,90); $yol.AddArc($kx+$kb-$r,$ky,$r,$r,270,90); $yol.AddArc($kx+$kb-$r,$ky+$kb-$r,$r,$r,0,90); $yol.AddArc($kx,$ky+$kb-$r,$r,$r,90,90); $yol.CloseFigure()
  $g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(70,255,255,255))), $yol)
  $g.DrawImage($logo, $x, $y, $s, $s)
  # Uygulama adı (iki satır, beyaz)
  $g.TextRenderingHint='AntiAliasGridFit'
  $yazi = New-Object System.Drawing.Font('Segoe UI Semibold', [single]($w*0.085), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
  $bicim = New-Object System.Drawing.StringFormat; $bicim.Alignment='Center'
  $g.DrawString("Model Eğitim`nAsistanı", $yazi, $beyaz, (New-Object System.Drawing.RectangleF(0, ($y+$s+$p*2.2), $w, ($w*0.4))), $bicim)
  $g.Dispose(); Kaydet $bmp $o[2]
}
# Üst şerit (diğer sayfalar): beyaz zemin üzerinde logo
foreach ($o in @(@(55,'sihirbaz-kucuk.bmp'), @(138,'sihirbaz-kucuk-250.bmp'))) {
  $n=$o[0]; $bmp = New-Object System.Drawing.Bitmap($n,$n, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $g=[System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode='HighQualityBicubic'; $g.Clear([System.Drawing.Color]::White)
  $g.DrawImage($logo, 0, 0, $n, $n); $g.Dispose(); Kaydet $bmp $o[1]
}
Get-ChildItem $Hedef -Filter *.bmp | ForEach-Object { "$($_.Name)  $($_.Length)" }
