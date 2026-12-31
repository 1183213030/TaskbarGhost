param(
    [ValidateSet("framework-dependent", "self-contained")]
    [string]$Mode = "framework-dependent",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

function Resolve-DotNet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $defaultPath = "C:\Program Files\dotnet\dotnet.exe"
    if (Test-Path $defaultPath) { return $defaultPath }
    throw "dotnet SDK not found. Please install .NET 10 SDK (x64)."
}

$dotnet = Resolve-DotNet
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot "src\TaskbarGhost\TaskbarGhost.csproj"
$outputDir = Join-Path $repoRoot "releases\$Mode-win-x64"
$selfContained = if ($Mode -eq "self-contained") { "true" } else { "false" }

Write-Host "Publishing TaskbarGhost ($Configuration | win-x64 | $Mode) to $outputDir..."
& $dotnet publish $project -c $Configuration -r win-x64 --self-contained $selfContained -o $outputDir
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$exePath = Join-Path $outputDir "TaskbarGhost.exe"
if (Test-Path $exePath) {
    $hash = Get-FileHash -Path $exePath -Algorithm SHA256
    Write-Host "SHA256 ($($hash.Path)): $($hash.Hash)"
}

Write-Host "Publish succeeded."
