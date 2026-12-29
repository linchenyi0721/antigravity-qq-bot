# Builds Native Windows Desktop App + System Tray: dist\AntigravityQQAgent.exe
# Zero NuGet, zero Visual Studio / .NET SDK required — uses Windows built-in .NET Framework 4.x csc.exe + WPF.

param(
    [string]$OutExe = ""
)

$ErrorActionPreference = 'Stop'

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectDir = Split-Path -Parent $ScriptDir
$DistDir = Join-Path $ProjectDir "dist"
New-Item -ItemType Directory -Force -Path $DistDir | Out-Null

$IconDir = if ($OutExe) { Split-Path -Parent $OutExe } else { $DistDir }
New-Item -ItemType Directory -Force -Path $IconDir | Out-Null
$IconPath = Join-Path $IconDir "AppIcon.ico"

$NeedIconWrite = $true
if (Test-Path $IconPath) {
    try {
        $fsIco = [System.IO.File]::Open($IconPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $fsIco.Close()
    } catch {
        $NeedIconWrite = $false
    }
}
$WasRunning = $false
if (-not $OutExe) {
    $DefaultExe = Join-Path $DistDir "AntigravityQQAgent.exe"
    $OutExe = $DefaultExe
    if (Test-Path $DefaultExe) {
        $Locked = $false
        try {
            $fsCheck = [System.IO.File]::Open($DefaultExe, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
            $fsCheck.Close()
        } catch {
            $Locked = $true
        }
        if ($Locked) {
            try {
                $quitEvt = [System.Threading.EventWaitHandle]::OpenExisting("Local\AntigravityQQAgentStudioQuit")
                [void]$quitEvt.Set()
                $quitEvt.Close()
                $WasRunning = $true
                for ($w = 0; $w -lt 20; $w++) {
                    Start-Sleep -Milliseconds 120
                    try {
                        $fsRetry = [System.IO.File]::Open($DefaultExe, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
                        $fsRetry.Close()
                        $Locked = $false
                        break
                    } catch {}
                }
            } catch {}
            if ($Locked) {
                throw "AntigravityQQAgent.exe 正在运行中，请先右键右下角系统托盘图标退出后再重新编译。"
            }
        }
    }
    $StaleNext = Join-Path $DistDir "AntigravityQQAgent.next.exe"
    if (Test-Path $StaleNext) {
        Remove-Item -Path $StaleNext -Force -ErrorAction SilentlyContinue
    }
}

Write-Output "=== Building Native Windows App: AntigravityQQAgent.exe ==="

# 1. Generate high-DPI 16-bit Pixel-Art Starport x BanG Dream AppIcon.ico via System.Drawing
Add-Type -AssemblyName System.Drawing
$Bmp = New-Object System.Drawing.Bitmap(256, 256)
$G = [System.Drawing.Graphics]::FromImage($Bmp)
$G.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
$G.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$G.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$G.Clear([System.Drawing.Color]::Transparent)

$Ink = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 9, 11, 27))
$Rim = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 144, 165, 255))
$Gem = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 101, 248, 238))
$Fill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 25, 28, 54))
$Hi = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 58, 62, 104))
$Gold = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 214, 92))
$Pink = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 107, 158))
$White = [System.Drawing.Brushes]::White

# Stepped 16x16 pixel keycap scaled 16x -> 256x256
$S = 16
$G.FillRectangle($Ink, 2*$S, 0, 12*$S, 16*$S)
$G.FillRectangle($Ink, 1*$S, 1*$S, 14*$S, 14*$S)
$G.FillRectangle($Ink, 0, 2*$S, 16*$S, 12*$S)
$G.FillRectangle($Rim, 2*$S, 1*$S, 12*$S, 14*$S)
$G.FillRectangle($Rim, 1*$S, 2*$S, 14*$S, 12*$S)
$G.FillRectangle($Fill, 2*$S, 2*$S, 12*$S, 12*$S)
$G.FillRectangle($Hi, 3*$S, 2*$S, 10*$S, 1*$S)
$G.FillRectangle($Hi, 2*$S, 3*$S, 1*$S, 10*$S)
$G.FillRectangle($Gem, 2*$S, 2*$S, $S, $S)
$G.FillRectangle($Gem, 13*$S, 2*$S, $S, $S)
$G.FillRectangle($Gem, 2*$S, 13*$S, $S, $S)
$G.FillRectangle($Gem, 13*$S, 13*$S, $S, $S)

# Pixel Star Beat emblem in center
$StarGrid = @(
  "......GG......",
  ".....GWWG.....",
  "....GGPPGG....",
  ".GGGGPWWPGGGG.",
  "GGPPPPWWPPPPGG",
  ".GGPPWWWWPPGG.",
  "..GGPPWWPPGG..",
  "...GGPPPPGG...",
  "..GGPP..PPGG..",
  "..GG......GG.."
)
for ($ry = 0; $ry -lt $StarGrid.Length; $ry++) {
  $row = $StarGrid[$ry]
  for ($rx = 0; $rx -lt $row.Length; $rx++) {
    $ch = $row[$rx]
    if ($ch -eq 'G') { $G.FillRectangle($Gold, ($rx+1)*$S, ($ry+3)*$S, $S, $S) }
    elseif ($ch -eq 'P') { $G.FillRectangle($Pink, ($rx+1)*$S, ($ry+3)*$S, $S, $S) }
    elseif ($ch -eq 'W') { $G.FillRectangle($White, ($rx+1)*$S, ($ry+3)*$S, $S, $S) }
  }
}

$PngMs = New-Object System.IO.MemoryStream
$Bmp.Save($PngMs, [System.Drawing.Imaging.ImageFormat]::Png)
$PngBytes = $PngMs.ToArray()

if ($NeedIconWrite) {
    $IcoFs = [System.IO.File]::Open($IconPath, [System.IO.FileMode]::Create)
    $Bw = New-Object System.IO.BinaryWriter($IcoFs)
    # ICONDIR (1 PNG image, 256x256 -> width=0, height=0)
    $Bw.Write([UInt16]0)
    $Bw.Write([UInt16]1)
    $Bw.Write([UInt16]1)
    $Bw.Write([Byte]0)
    $Bw.Write([Byte]0)
    $Bw.Write([Byte]0)
    $Bw.Write([Byte]0)
    $Bw.Write([UInt16]1)
    $Bw.Write([UInt16]32)
    $Bw.Write([UInt32]$PngBytes.Length)
    $Bw.Write([UInt32]22)
    $Bw.Write($PngBytes)
    $Bw.Flush()
    $IcoFs.Close()
}
$G.Dispose()
$Bmp.Dispose()
Write-Output "1. Generated Aurora icon: $IconPath"

# 2. Compile WPF + System Tray Sources via built-in .NET Framework csc.exe
$FwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
if (-not (Test-Path (Join-Path $FwDir "csc.exe"))) {
    $FwDir = "C:\Windows\Microsoft.NET\Framework\v4.0.30319"
}
$Csc = Join-Path $FwDir "csc.exe"
$WpfDir = Join-Path $FwDir "WPF"

$Sources = Get-ChildItem (Join-Path $ProjectDir "windows\Sources\*.cs") | ForEach-Object { $_.FullName }
$Refs = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll",
    "/r:System.Xaml.dll",
    "/r:$(Join-Path $WpfDir 'WindowsBase.dll')",
    "/r:$(Join-Path $WpfDir 'PresentationCore.dll')",
    "/r:$(Join-Path $WpfDir 'PresentationFramework.dll')"
)

# Use /target:winexe so launching from Explorer opens zero background console window,
# while still outputting JSON cleanly when piped in `--self-test`!
& $Csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$IconPath" "/out:$OutExe" @Refs @Sources
if ($LASTEXITCODE -ne 0) {
    throw "Failed to compile AntigravityQQAgent.exe (exit code $LASTEXITCODE)"
}

Write-Output "2. Compiled native Windows Studio executable: $OutExe"
if ($WasRunning) {
    Start-Process -FilePath $OutExe
    Write-Output "3. Relaunched updated AntigravityQQAgent.exe"
}
