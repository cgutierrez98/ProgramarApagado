Add-Type -AssemblyName System.Drawing
$src = 'assets\\boton-de-encendido-apagado.png'
$dst = 'assets\\appicon.ico'
# If `appicon.ico` already exists we consider the icon step done.
if (Test-Path $dst) { Write-Host "ICO_EXISTS"; exit 0 }
# If PNG source is missing, skip creating ICO (we now prefer vector resources).
if (-not (Test-Path $src)) { Write-Host "MISSING_SRC - skipping ico generation (using vector icons)"; exit 0 }
$sizes = @(16,32,48,64,128,256)
$imgs = @()
$img = [System.Drawing.Image]::FromFile($src)
foreach ($s in $sizes) {
  $bmp = New-Object System.Drawing.Bitmap $s,$s
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
  $g.Clear([System.Drawing.Color]::Transparent)
  $g.DrawImage($img, 0, 0, $s, $s)
  $ms = New-Object System.IO.MemoryStream
  $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
  $data = $ms.ToArray()
  $imgs += ,@{size=$s; bytes=$data; len=$data.Length}
  $g.Dispose(); $bmp.Dispose(); $ms.Dispose()
}
$bw = New-Object System.IO.BinaryWriter([System.IO.File]::Open($dst, [System.IO.FileMode]::Create))
# ICONDIR
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$imgs.Count)
$offset = 6 + 16 * $imgs.Count
foreach ($it in $imgs) {
  $w = if ($it.size -eq 256) { 0 } else { $it.size }
  $h = if ($it.size -eq 256) { 0 } else { $it.size }
  $bw.Write([byte]$w)
  $bw.Write([byte]$h)
  $bw.Write([byte]0)
  $bw.Write([byte]0)
  $bw.Write([uint16]0)
  $bw.Write([uint16]32)
  $bw.Write([uint32]$it.len)
  $bw.Write([uint32]$offset)
  $offset += $it.len
}
foreach ($it in $imgs) { $bw.Write($it.bytes) }
$bw.Close()
Write-Host 'ICO_OK'
