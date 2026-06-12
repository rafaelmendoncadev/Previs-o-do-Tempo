$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-WeatherIconBitmap {
    param([int]$Size)

    $bmp = New-Object System.Drawing.Bitmap $Size, $Size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic

    $rect = New-Object System.Drawing.Rectangle 0, 0, $Size, $Size
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, `
        ([System.Drawing.Color]::FromArgb(255, 2, 132, 199)), `
        ([System.Drawing.Color]::FromArgb(255, 56, 189, 248)), `
        45
    $g.FillRectangle($brush, $rect)

    $scale = $Size / 456.0

    $sunX = [int](310 * $scale)
    $sunY = [int](130 * $scale)
    $sunR = [int](62 * $scale)
    $sunBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 245, 158, 11))
    $g.FillEllipse($sunBrush, ($sunX - $sunR), ($sunY - $sunR), ($sunR * 2), ($sunR * 2))

    $cloudBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $cx = [int](210 * $scale)
    $cy = [int](268 * $scale)
    $g.FillEllipse($cloudBrush, ($cx - [int](118 * $scale)), ($cy - [int](68 * $scale)), [int](236 * $scale), [int](136 * $scale))
    $g.FillEllipse($cloudBrush, ([int](130 * $scale) - [int](72 * $scale)), ([int](288 * $scale) - [int](52 * $scale)), [int](144 * $scale), [int](104 * $scale))
    $g.FillEllipse($cloudBrush, ([int](290 * $scale) - [int](82 * $scale)), ([int](288 * $scale) - [int](56 * $scale)), [int](164 * $scale), [int](112 * $scale))
    $g.FillEllipse($cloudBrush, ($cx - [int](92 * $scale)), ([int](248 * $scale) - [int](58 * $scale)), [int](184 * $scale), [int](116 * $scale))

    $tx = [int](118 * $scale)
    $ty = [int](168 * $scale)
    $tw = [int](22 * $scale)
    $th = [int](88 * $scale)
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $g.FillRectangle($white, $tx, $ty, $tw, $th)
    $bulbR = [int](24 * $scale)
    $bulbX = [int](129 * $scale)
    $bulbY = [int](268 * $scale)
    $g.FillEllipse($white, ($bulbX - $bulbR), ($bulbY - $bulbR), ($bulbR * 2), ($bulbR * 2))
    $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 2, 132, 199))
    $g.FillRectangle($blue, ([int](124 * $scale)), ([int](188 * $scale)), [int](12 * $scale), [int](62 * $scale))
    $innerR = [int](14 * $scale)
    $g.FillEllipse($blue, ($bulbX - $innerR), ($bulbY - $innerR), ($innerR * 2), ($innerR * 2))

    $g.Dispose()
    return $bmp
}

function Get-BitmapDataBytes {
    param([System.Drawing.Bitmap]$Bitmap)

    $rect = New-Object System.Drawing.Rectangle 0, 0, $Bitmap.Width, $Bitmap.Height
    $data = $Bitmap.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $length = [Math]::Abs($data.Stride) * $Bitmap.Height
        $bytes = New-Object byte[] $length
        [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $length)
        return $bytes, $data.Stride
    }
    finally {
        $Bitmap.UnlockBits($data)
    }
}

function Save-IconFile {
    param(
        [System.Drawing.Bitmap[]]$Images,
        [string]$Path
    )

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms

    $bw.Write([int16]0)
    $bw.Write([int16]1)
    $bw.Write([int16]$Images.Count)

    $imageDataList = New-Object System.Collections.Generic.List[byte[]]
    $offset = 6 + (16 * $Images.Count)

    foreach ($img in $Images) {
        $width = if ($img.Width -ge 256) { [byte]0 } else { [byte]$img.Width }
        $height = if ($img.Height -ge 256) { [byte]0 } else { [byte]$img.Height }

        $andMaskStride = [int][Math]::Ceiling($img.Width / 32.0) * 4
        $andMaskSize = $andMaskStride * $img.Height
        $xorSize = $img.Width * $img.Height * 4

        $dibSize = 40 + $xorSize + $andMaskSize
        $imageBytes = New-Object byte[] $dibSize
        $imageDataList.Add($imageBytes) | Out-Null

        $bw.Write($width)
        $bw.Write($height)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([int16]1)
        $bw.Write([int16]32)
        $bw.Write([int32]$dibSize)
        $bw.Write([int32]$offset)
        $offset += $dibSize
    }

    for ($i = 0; $i -lt $Images.Count; $i++) {
        $img = $Images[$i]
        $bytes = $imageDataList[$i]
        $w = $img.Width
        $h = $img.Height

        $header = [System.BitConverter]::GetBytes([int32]40)
        [Array]::Copy($header, 0, $bytes, 0, 4)
        [Array]::Copy([System.BitConverter]::GetBytes([int32]$w), 0, $bytes, 4, 4)
        [Array]::Copy([System.BitConverter]::GetBytes([int32]($h * 2)), 0, $bytes, 8, 4)
        [Array]::Copy([System.BitConverter]::GetBytes([int16]1), 0, $bytes, 12, 2)
        [Array]::Copy([System.BitConverter]::GetBytes([int16]32), 0, $bytes, 14, 2)
        [Array]::Copy([System.BitConverter]::GetBytes([int32]0), 0, $bytes, 16, 4)

        $pixelBytes, $stride = Get-BitmapDataBytes -Bitmap $img
        $rowSize = $w * 4
        $dest = 40
        for ($y = $h - 1; $y -ge 0; $y--) {
            $src = $y * $stride
            for ($x = 0; $x -lt $w; $x++) {
                $idx = $src + ($x * 4)
                $b = $pixelBytes[$idx]
                $g = $pixelBytes[$idx + 1]
                $r = $pixelBytes[$idx + 2]
                $a = $pixelBytes[$idx + 3]
                $bytes[$dest++] = $b
                $bytes[$dest++] = $g
                $bytes[$dest++] = $r
                $bytes[$dest++] = $a
            }
        }

        $bw.Write($bytes)
    }

    [System.IO.File]::WriteAllBytes($Path, $ms.ToArray())
    $bw.Dispose()
    $ms.Dispose()
}

$root = Split-Path -Parent $PSScriptRoot
$iconDir = Join-Path $root "Resources\AppIcon"
New-Item -ItemType Directory -Path $iconDir -Force | Out-Null

$sizes = @(16, 32, 48, 256)
$bitmaps = @()
foreach ($s in $sizes) {
    $bitmaps += New-WeatherIconBitmap -Size $s
}

$icoPath = Join-Path $iconDir "appicon.ico"
Save-IconFile -Images $bitmaps -Path $icoPath

foreach ($bmp in $bitmaps) { $bmp.Dispose() }

Write-Host "Icone ICO gerado: $icoPath"
