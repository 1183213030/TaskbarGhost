param(
    [ValidateSet("framework-dependent", "self-contained")]
    [string]$Mode = "self-contained",
    [string]$Configuration = "Release",
    [switch]$SingleFile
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
$suffix = if ($SingleFile) { "$Mode-singlefile-win-x64" } else { "$Mode-win-x64" }
$outputDir = Join-Path $repoRoot "releases\TaskbarGhost-$suffix"
$zipPath = Join-Path $repoRoot "releases\TaskbarGhost-$suffix.zip"
$checksumFile = Join-Path $repoRoot "releases\SHA256SUMS.txt"
$selfContained = if ($Mode -eq "self-contained") { "true" } else { "false" }

if (Test-Path $outputDir) {
    Remove-Item -Path $outputDir -Recurse -Force
}
if (Test-Path $zipPath) {
    Remove-Item -Path $zipPath -Force
}

$publishArgs = @(
    "publish", $project,
    "-c", $Configuration,
    "-r", "win-x64",
    "-p:Platform=x64",
    "--self-contained", $selfContained,
    "-o", $outputDir
)

if ($SingleFile) {
    $publishArgs += "-p:PublishSingleFile=true"
    if ($Mode -eq "self-contained") {
        $publishArgs += "-p:IncludeNativeLibrariesForSelfExtract=true"
    }
}

Write-Host "Publishing TaskbarGhost ($Configuration | win-x64 | $suffix) to $outputDir..."
& $dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Copy-Item -Path (Join-Path $repoRoot "README.md") -Destination $outputDir -Force
Copy-Item -Path (Join-Path $repoRoot "LICENSE") -Destination $outputDir -Force

Compress-Archive -Path (Join-Path $outputDir "*") -DestinationPath $zipPath -CompressionLevel Optimal

$files = Get-ChildItem -Path $outputDir -Recurse -File
$totalBytes = ($files | Measure-Object -Property Length -Sum).Sum
$exePath = Join-Path $outputDir "TaskbarGhost.exe"
$exeInfo = Get-Item $exePath
$zipInfo = Get-Item $zipPath

function Get-Sha256Hex([string]$FilePath) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $stream = [System.IO.File]::OpenRead($FilePath)
        try {
            $hashBytes = $sha.ComputeHash($stream)
            return ([System.BitConverter]::ToString($hashBytes) -replace "-", "")
        } finally {
            $stream.Dispose()
        }
    } finally {
        $sha.Dispose()
    }
}

$exeHash = Get-Sha256Hex $exePath
$zipHash = Get-Sha256Hex $zipPath

$checksumLines = @(
    "$exeHash  TaskbarGhost-$suffix/TaskbarGhost.exe",
    "$zipHash  TaskbarGhost-$suffix.zip"
)
Add-Content -Path $checksumFile -Value $checksumLines -Encoding UTF8

Write-Host ""
Write-Host "=== Publish Summary ($suffix) ==="
Write-Host ("Files       : {0}" -f $files.Count)
Write-Host ("Dir Size    : {0:N2} MB" -f ($totalBytes / 1MB))
Write-Host ("EXE Size    : {0:N2} MB" -f ($exeInfo.Length / 1MB))
Write-Host ("ZIP Size    : {0:N2} MB" -f ($zipInfo.Length / 1MB))
Write-Host ("SHA256 EXE  : {0}" -f $exeHash)
Write-Host ("SHA256 ZIP  : {0}" -f $zipHash)
Write-Host "Publish succeeded."
