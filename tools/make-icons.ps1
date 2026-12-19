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
    $background = New-RoundRectPath 0 0 512 512 104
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

Save-Png 512 $false (Join-Path $Root 'store\icon-512.png')
Save-Png 192 $false (Join-Path $Root 'store\icon-192.png')
Save-Ico (Join-Path $Root 'src\Nardy.App\Assets\nardy.ico') @(16, 32, 48, 64, 128, 256)

$mipmaps = @(
    @{ Folder = 'mipmap-mdpi'; Size = 48 },
    @{ Folder = 'mipmap-hdpi'; Size = 72 },
    @{ Folder = 'mipmap-xhdpi'; Size = 96 },
    @{ Folder = 'mipmap-xxhdpi'; Size = 144 },
    @{ Folder = 'mipmap-xxxhdpi'; Size = 192 }
)
foreach ($entry in $mipmaps)
{
    $folder = Join-Path $Root ('src\Nardy.App.Android\Resources\' + $entry.Folder)
    Save-Png $entry.Size $false (Join-Path $folder 'ic_launcher.png')
    Save-Png $entry.Size $true (Join-Path $folder 'ic_launcher_round.png')
}

Write-Output 'ICONS: OK'
