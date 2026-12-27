# Antigravity QQ-Agent — Native Windows One-Click Setup Script (x64 & ARM64)
# Zero Docker Desktop, Zero npm dependencies, Native WPF Studio + UIAutomation CUA!

param(
    [switch]$DownloadLagrange,
    [switch]$SkipPluginInstall,
    [switch]$SkipAppBuild,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

$ProjectDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Arch = $env:PROCESSOR_ARCHITECTURE
Write-Output "=== Antigravity QQ-Agent Native Windows Setup ==="
Write-Output "Project : $ProjectDir"
Write-Output "Arch    : $Arch (Windows $([Environment]::OSVersion.Version))"

# 1. Locate Node.js >= 22.5 (for built-in node:sqlite + FTS5 + native WebSocket)
$NodeCmd = Get-Command node -ErrorAction SilentlyContinue
$NodeBin = if ($NodeCmd) { $NodeCmd.Source } elseif (Test-Path "C:\Program Files\nodejs\node.exe") { "C:\Program Files\nodejs\node.exe" } else { $null }
if (-not $NodeBin) {
    throw "[ERROR] Node.js not found. Install Node.js 22.5+ / 24+ from https://nodejs.org or via: winget install OpenJS.NodeJS.LTS"
}

$NodeVer = & $NodeBin -v
Write-Output "Node.js : $NodeVer ($NodeBin)"
& $NodeBin -e "import('node:sqlite').then(({DatabaseSync})=>{const d=new DatabaseSync(':memory:');d.exec('CREATE VIRTUAL TABLE t USING fts5(x)');console.log('SQLite FTS5: OK');})"
if ($LASTEXITCODE -ne 0) {
    throw "[ERROR] Your Node.js ($NodeVer) lacks built-in node:sqlite FTS5. Please upgrade to Node 22.5+ / 24+."
}

Push-Location $ProjectDir
try {
    # 2. Initialize config.json & Lagrange.OneBot appsettings.json (matched Reverse WS token)
    Write-Output "`n--- Step 1: Syncing config.json & lagrange/appsettings.json ---"
    & $NodeBin scripts/init-lagrange.mjs

    # 3. Compile Native Windows UIAutomation Helper (WinCuaHelper.exe)
    Write-Output "`n--- Step 2: Building Native Windows UIAutomation Helper (WinCuaHelper.exe) ---"
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$ProjectDir\plugins\computer-use\native\build-win.ps1"

    # 4. Compile Native Windows Desktop Studio & System Tray App (dist\AntigravityQQAgent.exe)
    if (-not $SkipAppBuild) {
        Write-Output "`n--- Step 3: Building Native Windows Desktop Studio (dist\AntigravityQQAgent.exe) ---"
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$ProjectDir\scripts\build-windows-app.ps1"
    }

    # 4b. Optional Tencent SILK v3 voice decoder wheel (for Gemini native multimodal voice hearing)
    if (Test-Path "C:\Windows\py.exe") {
        try {
            & "C:\Windows\py.exe" -3 -m pip install --only-binary=:all: --quiet pysilk-mod 2>$null
            if ($LASTEXITCODE -eq 0) {
                Write-Output "Optional SILK_V3 Voice Decoder (pysilk-mod): OK"
            }
        } catch {}
    }

    # 5. Optional automatic download of Windows native Lagrange.OneBot.exe
    if ($DownloadLagrange) {
        Write-Output "`n--- Optional: Downloading Windows Lagrange.OneBot ---"
        $LagDir = Join-Path $ProjectDir "lagrange"
        New-Item -ItemType Directory -Force -Path $LagDir | Out-Null
        $TargetArch = if ($Arch -match "ARM64") { "win-arm64" } else { "win-x64" }
        try {
            $Rel = Invoke-RestMethod -Uri "https://api.github.com/repos/LagrangeDev/Lagrange.Core/releases" -Headers @{ "User-Agent" = "AntigravityQQBot" }
            $Asset = $null
            foreach ($r in $Rel) {
                foreach ($a in $r.assets) {
                    if ($a.name -match "Lagrange\.OneBot" -and $a.name -match $TargetArch) {
                        $Asset = $a
                        break
                    }
                }
                if ($Asset) { break }
            }
            if ($Asset) {
                $ArchivePath = Join-Path $LagDir $Asset.name
                Write-Output "Downloading $($Asset.name)..."
                Invoke-WebRequest -Uri $Asset.browser_download_url -OutFile $ArchivePath -UseBasicParsing
                if ($ArchivePath -match "\.zip$") {
                    Expand-Archive -Path $ArchivePath -DestinationPath $LagDir -Force
                } else {
                    & tar.exe -xf $ArchivePath -C $LagDir
                }
                $FoundExe = Get-ChildItem -Path $LagDir -Recurse -Filter "Lagrange.OneBot.exe" | Select-Object -First 1
                if ($FoundExe -and ($FoundExe.DirectoryName -ne $LagDir)) {
                    Copy-Item -Path $FoundExe.FullName -Destination (Join-Path $LagDir "Lagrange.OneBot.exe") -Force
                }
                Write-Output "Lagrange.OneBot ready in $LagDir"
            } else {
                Write-Output "[WARN] Could not auto-match Lagrange.OneBot release asset; download $TargetArch manually from https://github.com/LagrangeDev/Lagrange.Core/releases into $LagDir"
            }
        } catch {
            Write-Output "[WARN] Auto-download skipped ($($_.Exception.Message)). You can place Lagrange.OneBot.exe into $LagDir or use NapCat / SnowLuma."
        }
    }

    # 6. Install Antigravity Global Plugins (~/.gemini/config/plugins/{qq-agent,computer-use})
    if (-not $SkipPluginInstall) {
        Write-Output "`n--- Step 4: Installing Antigravity Plugins (qq-agent + computer-use) ---"
        & $NodeBin scripts/install-plugin.mjs
    }

    # 7. Run Full Verification Suite
    if (-not $SkipTests) {
        Write-Output "`n--- Step 5: Running Full Automated Test Suite ---"
        & $NodeBin scripts/run-tests.mjs
        if ($LASTEXITCODE -ne 0) {
            throw "Automated verification test suite failed!"
        }
    }

    $TokenFile = Join-Path $ProjectDir "data\control-token"
    $TokenHint = if (Test-Path $TokenFile) { (Get-Content $TokenFile -Raw).Trim() } else { "<auto-generated-on-first-start>" }

    Write-Output "`n=== Native Windows Setup Complete! ==="
    Write-Output "1. Enable 'QQ Agent (Memory-First)' (and optional 'Computer Use') in Antigravity App -> Plugins -> Installed."
    Write-Output "2. Launch the Native Windows Desktop & System Tray Studio:"
    Write-Output "   Start-Process `"$ProjectDir\dist\AntigravityQQAgent.exe`""
    Write-Output "3. Connect QQ (choose any of 3 native Windows backends):"
    Write-Output "   [A] Zero-GUI Headless Lagrange.OneBot: Put Lagrange.OneBot.exe into '$ProjectDir\lagrange\' and click '获取二维码' inside Studio!"
    Write-Output "   [B] NapCat.Win / LLOneBot: Point Reverse WebSocket to ws://127.0.0.1:3001/onebot/v11/ws (token in config.json)."
    Write-Output "   [C] SnowLuma: Set snowlumaHomeDir in Studio Settings (auto-discovers forward HTTP/WS tokens)."
    Write-Output "4. Or open Management WebUI directly: http://127.0.0.1:3190/?token=$TokenHint"
} finally {
    Pop-Location
}
