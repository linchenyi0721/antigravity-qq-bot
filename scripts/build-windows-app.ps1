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

if (Test-Path $IconPath) {
    try {
        $fsIco = [System.IO.File]::Open($IconPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $fsIco.Close()
    } catch {
        $NeedIconWrite = $false
    }
}

Write-Output "=== Building Native Windows App: AntigravityQQAgent.exe ==="

# 1. Generate clean modern universal "AQ" Aurora Studio AppIcon.ico (live window icon switches dynamically per theme!)
Add-Type -AssemblyName System.Drawing
$Bmp = New-Object System.Drawing.Bitmap(256, 256)
$G = [System.Drawing.Graphics]::FromImage($Bmp)
$G.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$G.Clear([System.Drawing.Color]::Transparent)

$Rect = New-Object System.Drawing.Rectangle(12, 12, 232, 232)
$Grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    $Rect,
    [System.Drawing.Color]::FromArgb(255, 79, 124, 255),
    [System.Drawing.Color]::FromArgb(255, 139, 92, 246),
    45.0
)
$Path = New-Object System.Drawing.Drawing2D.GraphicsPath
$Diam = 96
$Path.AddArc(12, 12, $Diam, $Diam, 180, 90)
$Path.AddArc(244 - $Diam, 12, $Diam, $Diam, 270, 90)
$Path.AddArc(244 - $Diam, 244 - $Diam, $Diam, $Diam, 0, 90)
$Path.AddArc(12, 244 - $Diam, $Diam, $Diam, 90, 90)
$Path.CloseFigure()
$G.FillPath($Grad, $Path)

$BorderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(90, 255, 255, 255), 6.0)
$G.DrawPath($BorderPen, $Path)

$Font = New-Object System.Drawing.Font("Segoe UI", 96.0, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$Sf = New-Object System.Drawing.StringFormat
$Sf.Alignment = [System.Drawing.StringAlignment]::Center
$Sf.LineAlignment = [System.Drawing.StringAlignment]::Center
$G.DrawString("AQ", $Font, [System.Drawing.Brushes]::White, (New-Object System.Drawing.RectangleF(0, 4, 256, 256)), $Sf)

$Font.Dispose()
$BorderPen.Dispose()
$Path.Dispose()
$Grad.Dispose()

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
