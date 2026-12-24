# Builds native Windows UIAutomation Computer Use Helper (WinCuaHelper.exe)
# using Windows built-in .NET Framework 4.x csc.exe (zero external SDK / zero NuGet).

$ErrorActionPreference = 'Stop'

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$PluginRoot = Split-Path -Parent $ScriptDir
$BinDir = if ($env:CUA_BIN_DIR) { $env:CUA_BIN_DIR } else { Join-Path $PluginRoot "bin" }
New-Item -ItemType Directory -Force -Path $BinDir | Out-Null

$OutExe = Join-Path $BinDir "WinCuaHelper.exe"
$SrcFile = Join-Path $ScriptDir "WinCuaHelper.cs"

$FwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
if (-not (Test-Path (Join-Path $FwDir "csc.exe"))) {
    $FwDir = "C:\Windows\Microsoft.NET\Framework\v4.0.30319"
}
$Csc = Join-Path $FwDir "csc.exe"
if (-not (Test-Path $Csc)) {
    throw "Built-in .NET Framework csc.exe not found at $Csc"
}

$WpfDir = Join-Path $FwDir "WPF"
$Refs = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll",
    "/r:$(Join-Path $WpfDir 'UIAutomationClient.dll')",
    "/r:$(Join-Path $WpfDir 'UIAutomationTypes.dll')",
    "/r:$(Join-Path $WpfDir 'WindowsBase.dll')"
)

& $Csc /nologo /target:exe /optimize+ /platform:anycpu "/out:$OutExe" @Refs $SrcFile
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed to compile WinCuaHelper.exe (exit code $LASTEXITCODE)"
}

Write-Output "Built $OutExe"
