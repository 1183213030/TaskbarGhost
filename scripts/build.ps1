param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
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
$solution = Join-Path $repoRoot "TaskbarGhost.sln"

Write-Host "Building TaskbarGhost ($Configuration | x64)..."
& $dotnet build $solution -c $Configuration -p:Platform=x64
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "Build succeeded."
