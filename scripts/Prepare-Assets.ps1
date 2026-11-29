$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root 'src/PartCount/Assets'
New-Item -ItemType Directory -Force $target | Out-Null
$revision = 'e092f64986083853d2f9882eccbb00b7a5906ce8'
$base = "https://raw.githubusercontent.com/Saitama21/part-counter/$revision"
$files = @('01_header.png','02_plan_panel_clean.png','ECFB59CC-E401-4688-BA14-0F2E2F385BBA.png','04_led_field_clean.png','08_progress_bar.png','09_minus_button_idle.png','09_minus_button_pressed.png','09_minus_button_disabled.png','10_plus_button_idle.png','10_plus_button_pressed.png','11_reset_button.png','12_new_batch_tab.png','13_history_tab.png','14_settings_tab.png','production-center-icon-192.png')
foreach ($file in $files) {
  $path = Join-Path $target $file
  Invoke-WebRequest -Uri "$base/$file" -OutFile $path
  $bytes = [IO.File]::ReadAllBytes($path)
  if ($bytes.Length -lt 24 -or $bytes[0] -ne 137 -or $bytes[1] -ne 80 -or $bytes[2] -ne 78 -or $bytes[3] -ne 71) { throw "Invalid PNG: $file" }
}
# ICO container with the original 192px PNG payload (Vista+).
$png = [IO.File]::ReadAllBytes((Join-Path $target 'production-center-icon-192.png'))
$stream = [IO.File]::Create((Join-Path $target 'PartCount.ico'))
$writer = [IO.BinaryWriter]::new($stream)
try {
  $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]1)
  $writer.Write([byte]192); $writer.Write([byte]192); $writer.Write([byte]0); $writer.Write([byte]0)
  $writer.Write([uint16]1); $writer.Write([uint16]32); $writer.Write([uint32]$png.Length); $writer.Write([uint32]22); $writer.Write($png)
} finally { $writer.Dispose() }
