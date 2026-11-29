$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root 'src/PartCount/Assets'
New-Item -ItemType Directory -Force $target | Out-Null
$revision = 'e092f64986083853d2f9882eccbb00b7a5906ce8'
$base = "https://raw.githubusercontent.com/Saitama21/part-counter/$revision"
$files = @('01_header.png','02_plan_panel_clean.png','ECFB59CC-E401-4688-BA14-0F2E2F385BBA.png','04_led_field_clean.png','08_progress_bar.png','09_minus_button_idle.png','09_minus_button_pressed.png','09_minus_button_disabled.png','10_plus_button_idle.png','10_plus_button_pressed.png','11_reset_button.png','12_new_batch_tab.png','13_history_tab.png','14_settings_tab.png','production-center-icon-192.png')
foreach ($file in $files) {
  $path = Join-Path $target $file
  $temp = "$path.download"
  Invoke-WebRequest -UseBasicParsing -Uri "$base/$file" -OutFile $temp
  try {
    $src = [System.Drawing.Image]::FromFile($temp)
    try {
      $bmp = [System.Drawing.Bitmap]::new($src.Width,$src.Height,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
      try {
        $graphics = [System.Drawing.Graphics]::FromImage($bmp)
        try {
          $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
          $graphics.DrawImageUnscaled($src,0,0)
        } finally { $graphics.Dispose() }
        $bmp.Save($path,[System.Drawing.Imaging.ImageFormat]::Png)
        Write-Host "Validated and normalized $file ($($bmp.Width)x$($bmp.Height))"
      } finally { $bmp.Dispose() }
    } finally { $src.Dispose() }
  } finally { Remove-Item $temp -ErrorAction SilentlyContinue }
}
# Standard 32-bit DIB icon frames rather than a PNG-only ICO.
$source = [System.Drawing.Image]::FromFile((Join-Path $target 'production-center-icon-192.png'))
$sizes = @(16,32,48,64,128)
$frames = @()
try {
  foreach($size in $sizes) {
    $bmp = [System.Drawing.Bitmap]::new($size,$size,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
      $g = [System.Drawing.Graphics]::FromImage($bmp)
      try {
        $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.DrawImage($source,0,0,$size,$size)
      } finally { $g.Dispose() }
      $ms = [IO.MemoryStream]::new()
      $bw = [IO.BinaryWriter]::new($ms)
      try {
        $maskStride = [int]([Math]::Ceiling($size / 32.0)*4)
        $bw.Write([int]40); $bw.Write([int]$size); $bw.Write([int]($size*2))
        $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([int]0)
        $bw.Write([int]($size*$size*4)); 1..4 | ForEach-Object { $bw.Write([int]0) }
        for($y=$size-1;$y -ge 0;$y--){
          for($x=0;$x -lt $size;$x++){
            $p=$bmp.GetPixel($x,$y)
            $bw.Write([byte]$p.B);$bw.Write([byte]$p.G);$bw.Write([byte]$p.R);$bw.Write([byte]$p.A)
          }
        }
        for($y=$size-1;$y -ge 0;$y--){
          $mask=New-Object byte[] $maskStride
          for($x=0;$x -lt $size;$x++){
            if($bmp.GetPixel($x,$y).A -eq 0){
              $i=[int][Math]::Floor($x/8)
              $mask[$i]=[byte]($mask[$i] -bor (128 -shr ($x%8)))
            }
          }
          $bw.Write([byte[]]$mask)
        }
        $bw.Flush()
        $frames += ,($ms.ToArray())
      } finally { $bw.Dispose() }
    } finally { $bmp.Dispose() }
  }
} finally { $source.Dispose() }
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $target 'PartCount.ico')))
try {
  $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
  $offset=6+16*$sizes.Count
  for($i=0;$i -lt $sizes.Count;$i++){
    $writer.Write([byte]$sizes[$i]);$writer.Write([byte]$sizes[$i]);$writer.Write([byte]0);$writer.Write([byte]0)
    $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$frames[$i].Length);$writer.Write([uint32]$offset)
    $offset+=$frames[$i].Length
  }
  foreach($frame in $frames){$writer.Write([byte[]]$frame)}
} finally { $writer.Dispose() }
$icon=[System.Drawing.Icon]::new((Join-Path $target 'PartCount.ico'))
$icon.Dispose()
