<#
.SYNOPSIS
    Generates all required Microsoft Store MSIX PNG tile assets from src\ApriTweaker.UI\Assets\ApriTweaker.ico.
#>
[CmdletBinding()]
param(
    [string]$SourceIcon = "",
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
if ([string]::IsNullOrWhiteSpace($SourceIcon)) {
    $SourceIcon = Join-Path $repoRoot "src\ApriTweaker.UI\Assets\ApriTweaker.ico"
}
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $PSScriptRoot "Assets"
}

if (-not (Test-Path $SourceIcon)) {
    throw "Source icon not found: $SourceIcon"
}

New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null

Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName System.Drawing

# Decode highest-resolution frame from ICO via WPF IconBitmapDecoder (supports PNG-compressed 256x256 ICO frames)
$fs = [System.IO.File]::OpenRead($SourceIcon)
try {
    $decoder = New-Object System.Windows.Media.Imaging.IconBitmapDecoder(
        $fs,
        [System.Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,
        [System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad)
    $bestFrame = $decoder.Frames | Sort-Object PixelWidth -Descending | Select-Object -First 1
    $ms = New-Object System.IO.MemoryStream
    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bestFrame))
    $encoder.Save($ms)
    $ms.Position = 0
    $sourceBitmap = New-Object System.Drawing.Bitmap($ms)
}
finally {
    $fs.Dispose()
}

$specs = @(
    @{ Name = "StoreLogo.png";                    W = 50;  H = 50  },
    @{ Name = "StoreLogo.scale-200.png";          W = 100; H = 100 },
    @{ Name = "Square44x44Logo.png";              W = 44;  H = 44  },
    @{ Name = "Square44x44Logo.scale-200.png";    W = 88;  H = 88  },
    @{ Name = "Square71x71Logo.png";              W = 71;  H = 71  },
    @{ Name = "Square71x71Logo.scale-200.png";    W = 142; H = 142 },
    @{ Name = "Square150x150Logo.png";            W = 150; H = 150 },
    @{ Name = "Square150x150Logo.scale-200.png";  W = 300; H = 300 },
    @{ Name = "Wide310x150Logo.png";              W = 310; H = 150 },
    @{ Name = "Wide310x150Logo.scale-200.png";    W = 620; H = 300 },
    @{ Name = "Square310x310Logo.png";            W = 310; H = 310 }
)

try {
    foreach ($spec in $specs) {
        $bmp = New-Object System.Drawing.Bitmap($spec.W, $spec.H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $gfx = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $gfx.Clear([System.Drawing.Color]::Transparent)
            $gfx.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $gfx.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $gfx.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $gfx.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality

            # Fit square icon centered with subtle padding for wide/large tiles
            $minDim = [Math]::Min($spec.W, $spec.H)
            $padFactor = if ($spec.W -gt $spec.H) { 0.72 } elseif ($minDim -ge 150) { 0.68 } else { 0.88 }
            $drawSize = [int][Math]::Round($minDim * $padFactor)
            $x = [int][Math]::Floor(($spec.W - $drawSize) / 2)
            $y = [int][Math]::Floor(($spec.H - $drawSize) / 2)

            $gfx.DrawImage($sourceBitmap, $x, $y, $drawSize, $drawSize)
            $outFile = Join-Path $OutputDir $spec.Name
            $bmp.Save($outFile, [System.Drawing.Imaging.ImageFormat]::Png)
            Write-Host "Generated $($spec.Name) ($($spec.W)x$($spec.H))"
        }
        finally {
            $gfx.Dispose()
            $bmp.Dispose()
        }
    }
}
finally {
    $sourceBitmap.Dispose()
    $ms.Dispose()
}

Write-Host "Store visual assets generated in: $OutputDir" -ForegroundColor Green
