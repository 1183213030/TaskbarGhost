param(
    [string]$TargetExe = "",
    [switch]$Remove
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($TargetExe)) {
    $localExe = Join-Path $PSScriptRoot "TaskbarGhost.exe"
    if (Test-Path $localExe) {
        $TargetExe = $localExe
    } else {
        $repoRoot = Split-Path -Parent $PSScriptRoot
        $candidate = Get-ChildItem (Join-Path $repoRoot "releases") -Recurse -Filter "TaskbarGhost.exe" -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending |
            Select-Object -First 1
        if ($candidate) {
            $TargetExe = $candidate.FullName
        }
    }
}

$desktopLnk = Join-Path ([Environment]::GetFolderPath("DesktopDirectory")) "TaskbarGhost.lnk"
$startMenuLnk = Join-Path ([Environment]::GetFolderPath("Programs")) "TaskbarGhost.lnk"

if ($Remove) {
    foreach ($p in @($desktopLnk, $startMenuLnk)) {
        if (Test-Path $p) {
            Remove-Item $p -Force
            Write-Host "Removed shortcut: $p"
        }
    }
    exit 0
}

if ([string]::IsNullOrWhiteSpace($TargetExe) -or -not (Test-Path $TargetExe)) {
    throw "TaskbarGhost.exe not found. Pass -TargetExe <full-path-to-TaskbarGhost.exe>."
}

$shell = New-Object -ComObject WScript.Shell
$workDir = Split-Path -Parent $TargetExe

foreach ($lnkPath in @($desktopLnk, $startMenuLnk)) {
    $sc = $shell.CreateShortcut($lnkPath)
    $sc.TargetPath = $TargetExe
    $sc.WorkingDirectory = $workDir
    $sc.Description = "TaskbarGhost - Windows 任务栏图标与窗口显示管理工具"
    $sc.IconLocation = "$TargetExe,0"
    $sc.Save()
    Write-Host "Created shortcut: $lnkPath -> $TargetExe"
}
