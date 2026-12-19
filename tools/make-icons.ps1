# tools/make-icons.ps1 — рисует иконку «доска с шашками» и сохраняет PNG, ICO и mipmap для Android (спека 22, §5).
# Без новых пакетов: System.Drawing из Windows PowerShell 5.1.

param([string]$Root)

if (-not $Root)
{
    $Root = Split-Path -Parent $PSScriptRoot
}

Add-Type -AssemblyName System.Drawing

function New-RoundRectPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r)
{
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-Color([int]$r, [int]$g, [int]$b, [int]$a = 255)
{
    return [System.Drawing.Color]::FromArgb($a, $r, $g, $b)
}

function New-IconBitmap([int]$Size, [bool]$Round)
{
    $bitmap = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = $Size / 512.0
    if ($Round)
    {
        $clip = New-Object System.Drawing.Drawing2D.GraphicsPath
        $clip.AddEllipse([single]0, [single]0, [single]$Size, [single]$Size)
        $g.SetClip($clip)
    }

    # Фон: зелёное сукно с тёплым затемнением к низу.
    $background = New-RoundRectPath 0 0 (512 * $s) (512 * $s) (104 * $s)
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, 0)),
        (New-Object System.Drawing.PointF($Size, $Size)),
        (New-Color 46 125 50),
        (New-Color 27 94 32))
    $g.FillPath($bgBrush, $background)
    $bgBrush.Dispose()

    # Деревянная рама доски.
    $frame = New-RoundRectPath (52 * $s) (116 * $s) (408 * $s) (280 * $s) (32 * $s)
    $wood = New-Object System.Drawing.SolidBrush((New-Color 138 90 54))
    $g.FillPath($wood, $frame)
    $wood.Dispose()
    $framePen = New-Object System.Drawing.Pen((New-Color 78 47 27), ([single](10 * $s)))
    $g.DrawPath($framePen, $frame)
    $framePen.Dispose()

    # Игровое поле.
    $field = New-RoundRectPath (76 * $s) (140 * $s) (360 * $s) (232 * $s) (16 * $s)
    $fieldBrush = New-Object System.Drawing.SolidBrush((New-Color 233 211 163))
    $g.FillPath($fieldBrush, $field)
    $fieldBrush.Dispose()

    # Пункты: тёмные и светлые треугольники сверху и снизу.
    $darkPoint = New-Object System.Drawing.SolidBrush((New-Color 139 74 43))
    $lightPoint = New-Object System.Drawing.SolidBrush((New-Color 200 164 112))
    $columns = @(96, 146, 196, 246, 296, 346, 386)
    for ($i = 0; $i -lt $columns.Count; $i++)
    {
        $x = $columns[$i] * $s
        $brush = if ($i % 2 -eq 0) { $darkPoint } else { $lightPoint }
        $topPoints = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF($x, [single](152 * $s))),
            (New-Object System.Drawing.PointF(($x + 38 * $s), [single](152 * $s))),
            (New-Object System.Drawing.PointF(($x + 19 * $s), [single](238 * $s))))
        $g.FillPolygon($brush, $topPoints)
        $bottomPoints = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF($x, [single](360 * $s))),
            (New-Object System.Drawing.PointF(($x + 38 * $s), [single](360 * $s))),
            (New-Object System.Drawing.PointF(($x + 19 * $s), [single](274 * $s))))
        $g.FillPolygon($brush, $bottomPoints)
    }
    $darkPoint.Dispose()
    $lightPoint.Dispose()

    # Две шашки с тенью: белая и чёрная.
    Draw-Checker $g $s 184 256 58 (New-Color 246 241 227) (New-Color 216 205 187) (New-Color 32 24 20)
    Draw-Checker $g $s 328 256 58 (New-Color 38 38 43) (New-Color 80 80 92) (New-Color 180 190 210)

    $g.ResetClip()
    $g.Dispose()
    return $bitmap
}

function Draw-Checker($g, [double]$s, [double]$cx, [double]$cy, [double]$r, $face, $ring, $outline)
{
    $shadow = New-Object System.Drawing.SolidBrush((New-Color 0 0 0 70))
    $g.FillEllipse($shadow, [single](($cx - $r) * $s), [single](($cy - $r + 8) * $s), [single](2 * $r * $s), [single](2 * $r * $s))
    $shadow.Dispose()

    $faceBrush = New-Object System.Drawing.SolidBrush($face)
    $g.FillEllipse($faceBrush, [single](($cx - $r) * $s), [single](($cy - $r) * $s), [single](2 * $r * $s), [single](2 * $r * $s))
    $faceBrush.Dispose()

    $outlinePen = New-Object System.Drawing.Pen($outline, ([single](6 * $s)))
    $g.DrawEllipse($outlinePen, [single](($cx - $r) * $s), [single](($cy - $r) * $s), [single](2 * $r * $s), [single](2 * $r * $s))
    $outlinePen.Dispose()

    $ringPen = New-Object System.Drawing.Pen($ring, ([single](7 * $s)))
    $inner = $r - 18
    $g.DrawEllipse($ringPen, [single](($cx - $inner) * $s), [single](($cy - $inner) * $s), [single](2 * $inner * $s), [single](2 * $inner * $s))
    $ringPen.Dispose()
}

function Save-Png([int]$Size, [bool]$Round, [string]$Path)
{
    $directory = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $directory))
    {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }

    $bitmap = New-IconBitmap $Size $Round
    try
    {
        $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally
    {
        $bitmap.Dispose()
    }
}

function Get-PngBytes([int]$Size, [bool]$Round)
{
    $bitmap = New-IconBitmap $Size $Round
    try
    {
        $stream = New-Object System.IO.MemoryStream
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        return $stream.ToArray()
    }
    finally
    {
        $bitmap.Dispose()
    }
}

function Save-Ico([string]$Path, [int[]]$Sizes)
{
    $directory = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $directory))
    {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }

    $images = New-Object System.Collections.Generic.List[byte[]]
    foreach ($size in $Sizes)
    {
        $images.Add((Get-PngBytes $size $false))
    }

    $stream = [System.IO.File]::Create($Path)
    $writer = New-Object System.IO.BinaryWriter($stream)
    try
    {
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]$Sizes.Count)
        $offset = 6 + (16 * $Sizes.Count)
        for ($i = 0; $i -lt $Sizes.Count; $i++)
        {
            $sizeByte = if ($Sizes[$i] -ge 256) { [byte]0 } else { [byte]$Sizes[$i] }
            $writer.Write($sizeByte)
            $writer.Write($sizeByte)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$images[$i].Length)
            $writer.Write([uint32]$offset)
            $offset += $images[$i].Length
        }

        foreach ($image in $images)
        {
            $writer.Write($image)
        }
    }
    finally
    {
        $writer.Dispose()
        $stream.Dispose()
    }
}

function New-AdaptiveForegroundBitmap([int]$Size)
{
    $bitmap = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)
    # Художественная часть вписана в безопасную зону 108dp, фон adaptive задаётся цветом.
    $s = $Size / 108.0
    $frame = New-RoundRectPath (25 * $s) (35 * $s) (58 * $s) (38 * $s) (7 * $s)
    $wood = New-Object System.Drawing.SolidBrush((New-Color 138 90 54))
    $g.FillPath($wood, $frame)
    $wood.Dispose()
    $field = New-RoundRectPath (29 * $s) (39 * $s) (50 * $s) (30 * $s) (3 * $s)
    $fieldBrush = New-Object System.Drawing.SolidBrush((New-Color 233 211 163))
    $g.FillPath($fieldBrush, $field)
    $fieldBrush.Dispose()
    $darkPoint = New-Object System.Drawing.SolidBrush((New-Color 139 74 43))
    $lightPoint = New-Object System.Drawing.SolidBrush((New-Color 200 164 112))
    for ($i = 0; $i -lt 5; $i++)
    {
        $x = (34 + (9 * $i)) * $s
        $brush = if ($i % 2 -eq 0) { $darkPoint } else { $lightPoint }
        $top = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF($x, [single](40 * $s))),
            (New-Object System.Drawing.PointF(($x + 7 * $s), [single](40 * $s))),
            (New-Object System.Drawing.PointF(($x + 3.5 * $s), [single](53 * $s))))
        $g.FillPolygon($brush, $top)
        $bottom = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF($x, [single](68 * $s))),
            (New-Object System.Drawing.PointF(($x + 7 * $s), [single](68 * $s))),
            (New-Object System.Drawing.PointF(($x + 3.5 * $s), [single](55 * $s))))
        $g.FillPolygon($brush, $bottom)
    }
    $darkPoint.Dispose()
    $lightPoint.Dispose()
    Draw-Checker $g $s 43 54 8.5 (New-Color 246 241 227) (New-Color 216 205 187) (New-Color 32 24 20)
    Draw-Checker $g $s 65 54 8.5 (New-Color 38 38 43) (New-Color 80 80 92) (New-Color 180 190 210)
    $g.Dispose()
    return $bitmap
}

function Get-AdaptivePngBytes([int]$Size)
{
    $bitmap = New-AdaptiveForegroundBitmap $Size
    try
    {
        $stream = New-Object System.IO.MemoryStream
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        return $stream.ToArray()
    }
    finally
    {
        $bitmap.Dispose()
    }
}

function Save-AdaptivePng([int]$Size, [string]$Path)
{
    $directory = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $directory))
    {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }

    $bytes = Get-AdaptivePngBytes $Size
    [System.IO.File]::WriteAllBytes($Path, $bytes)
}

function Write-BigEndianUInt32([System.IO.BinaryWriter]$Writer, [uint32]$Value)
{
    $bytes = [byte[]]@(
        [byte](($Value -shr 24) -band 0xFF),
        [byte](($Value -shr 16) -band 0xFF),
        [byte](($Value -shr 8) -band 0xFF),
        [byte]($Value -band 0xFF))
    $Writer.Write($bytes)
}

function Save-Icns([string]$Path)
{
    $directory = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $directory))
    {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }

    $chunks = @(
        @{ Type = 'icp4'; Size = 16 },
        @{ Type = 'icp5'; Size = 32 },
        @{ Type = 'icp6'; Size = 64 },
        @{ Type = 'ic07'; Size = 128 },
        @{ Type = 'ic08'; Size = 256 },
        @{ Type = 'ic09'; Size = 512 },
        @{ Type = 'ic10'; Size = 1024 },
        @{ Type = 'ic11'; Size = 32 },
        @{ Type = 'ic12'; Size = 64 },
        @{ Type = 'ic13'; Size = 256 },
        @{ Type = 'ic14'; Size = 512 }
    )
    $payloads = New-Object System.Collections.Generic.List[byte[]]
    foreach ($chunk in $chunks)
    {
        $payloads.Add((Get-PngBytes $chunk.Size $false))
    }
    $total = 8
    foreach ($payload in $payloads) { $total += 8 + $payload.Length }
    $stream = [System.IO.File]::Create($Path)
    $writer = New-Object System.IO.BinaryWriter($stream)
    try
    {
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('icns'))
        Write-BigEndianUInt32 $writer $total
        for ($i = 0; $i -lt $chunks.Count; $i++)
        {
            $writer.Write([System.Text.Encoding]::ASCII.GetBytes($chunks[$i].Type))
            Write-BigEndianUInt32 $writer (8 + $payloads[$i].Length)
            $writer.Write($payloads[$i])
        }
    }
    finally
    {
        $writer.Dispose()
        $stream.Dispose()
    }
}

function Write-Utf8([string]$Path, [string]$Content)
{
    $directory = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $directory))
    {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }
    [System.IO.File]::WriteAllText($Path, $Content, (New-Object System.Text.UTF8Encoding($false)))
}

Save-Png 512 $false (Join-Path $Root 'store\icon-512.png')
Save-Png 192 $false (Join-Path $Root 'store\icon-192.png')
Save-Png 512 $false (Join-Path $Root 'src\Nardy.App\Assets\nardy-512.png')
Save-Png 256 $false (Join-Path $Root 'src\Nardy.App\Assets\nardy-256.png')
Save-Ico (Join-Path $Root 'src\Nardy.App\Assets\nardy.ico') @(16, 32, 48, 64, 128, 256)
Save-Icns (Join-Path $Root 'src\Nardy.App\Assets\nardy.icns')

$mipmaps = @(
    @{ Folder = 'mipmap-mdpi'; Size = 48; Foreground = 108 },
    @{ Folder = 'mipmap-hdpi'; Size = 72; Foreground = 162 },
    @{ Folder = 'mipmap-xhdpi'; Size = 96; Foreground = 216 },
    @{ Folder = 'mipmap-xxhdpi'; Size = 144; Foreground = 324 },
    @{ Folder = 'mipmap-xxxhdpi'; Size = 192; Foreground = 432 }
)
foreach ($entry in $mipmaps)
{
    $folder = Join-Path $Root ('src\Nardy.App.Android\Resources\' + $entry.Folder)
    Save-Png $entry.Size $false (Join-Path $folder 'ic_launcher.png')
    Save-Png $entry.Size $true (Join-Path $folder 'ic_launcher_round.png')
    Save-AdaptivePng $entry.Foreground (Join-Path $folder 'ic_launcher_foreground.png')
}

$androidXml = Join-Path $Root 'src\Nardy.App.Android\Resources'
Write-Utf8 (Join-Path $androidXml 'mipmap-anydpi-v26\ic_launcher.xml') @'
<?xml version="1.0" encoding="utf-8"?>
<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
  <background android:drawable="@color/ic_launcher_background" />
  <foreground android:drawable="@mipmap/ic_launcher_foreground" />
</adaptive-icon>
'@
Write-Utf8 (Join-Path $androidXml 'mipmap-anydpi-v26\ic_launcher_round.xml') @'
<?xml version="1.0" encoding="utf-8"?>
<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
  <background android:drawable="@color/ic_launcher_background" />
  <foreground android:drawable="@mipmap/ic_launcher_foreground" />
</adaptive-icon>
'@
Write-Utf8 (Join-Path $androidXml 'values\colors.xml') @'
<?xml version="1.0" encoding="utf-8"?>
<resources>
  <color name="ic_launcher_background">#1B5E20</color>
</resources>
'@
Write-Utf8 (Join-Path $Root 'packaging\linux\nardy.desktop') @'
[Desktop Entry]
Type=Application
Name=Nardy Engine
Name[ru]=Нарды
Comment=Backgammon with AI and friends
Exec=Nardy.App.Desktop
Icon=nardy
Categories=Game;BoardGame;
Terminal=false
'@

Write-Output 'ICONS: OK'
