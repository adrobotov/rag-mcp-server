#Requires -Version 5.1
<#
.SYNOPSIS
    Converts all Markdown files in the repository to PDF using pandoc.
.DESCRIPTION
    Scans the repository for .md files (excluding build output and testdata) and
    generates a corresponding .pdf file next to each .md file using pandoc.
    Supports watch mode for automatic regeneration on file changes.
.PARAMETER Watch
    Watch for changes to .md files and regenerate PDFs automatically.
.PARAMETER Force
    Regenerate PDFs even if they are up to date.
.PARAMETER Engine
    Pandoc PDF engine (default: auto-detect: xelatex, wkhtmltopdf, weasyprint).
.PARAMETER Exclude
    Additional directories to exclude (relative globs).
.EXAMPLE
    .\md-to-pdf.ps1              # Convert all changed/missing files
    .\md-to-pdf.ps1 -Force      # Convert all files
    .\md-to-pdf.ps1 -Watch      # Watch and convert on change
#>

[CmdletBinding()]
param(
    [switch]$Watch,
    [switch]$Force,
    [string]$Engine,
    [string[]]$Exclude = @()
)

$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path $PSScriptRoot -Parent

# Directories excluded from scanning (build output, test data, git internals)
$defaultExcludes = @(
    "bin", "obj", ".git", ".vs", ".vscode", "node_modules",
    "TestResults", "BenchmarkDotNet.Artifacts", ".data", ".testdata", "testdata"
)

# Directories excluded via <Compile Remove> in MCPserver.csproj style plus build artifacts
$excludePatterns = $defaultExcludes + $Exclude

function Test-IsExcluded {
    param([System.IO.FileInfo]$File)

    foreach ($pattern in $excludePatterns) {
        $relative = $File.FullName.Substring($RepoRoot.Length + 1)
        if ($relative -like "*\$pattern\*" -or $relative -like "$pattern\*") {
            return $true
        }
    }
    return $false
}

function Get-MarkdownFiles {
    Get-ChildItem -Path $RepoRoot -Recurse -Filter *.md -File |
        Where-Object { -not (Test-IsExcluded $_) }
}

function Convert-MdToPdf {
    param(
        [System.IO.FileInfo]$MdFile,
        [bool]$Force = $false
    )

    $pdfPath = [System.IO.Path]::ChangeExtension($MdFile.FullName, ".pdf")

    # Skip if PDF is newer than MD and -Force not specified
    if ((Test-Path $pdfPath) -and -not $Force) {
        $pdfTime = (Get-Item $pdfPath).LastWriteTime
        if ($pdfTime -ge $MdFile.LastWriteTime) {
            Write-Host "  = $($MdFile.FullName.Substring($RepoRoot.Length + 1)) (up to date)" -ForegroundColor DarkGray
            return $false
        }
    }

    $arguments = @(
        "$($MdFile.FullName)",
        "-o", $pdfPath,
        "--pdf-engine=$EngineName",
        "--metadata", "title=$( $MdFile.BaseName )",
        "--toc",
        "--standalone",
        "-V", "geometry:margin=2cm",
        "-V", "fontsize=11pt",
        "-V", "mainfont=Segoe UI"
    )

    try {
        & pandoc @arguments 2>&1 | Out-Null
        # Exit code 43 means there were warnings (e.g., broken images) but PDF was created
        if ((Test-Path $pdfPath) -and ($LASTEXITCODE -eq 0 -or $LASTEXITCODE -eq 43)) {
            Write-Host "  ✓ $($MdFile.FullName.Substring($RepoRoot.Length + 1)) -> PDF" -ForegroundColor Green
            return $true
        } else {
            Write-Host "  ✗ $($MdFile.FullName.Substring($RepoRoot.Length + 1)) (pandoc failed, exit $LASTEXITCODE)" -ForegroundColor Red
            return $false
        }
    } catch {
        Write-Host "  ✗ $($MdFile.FullName.Substring($RepoRoot.Length + 1)) ($_)" -ForegroundColor Red
        return $false
    }
}

# Resolve the PDF engine: explicit parameter, then auto-detect
$EngineName = $Engine
if (-not $EngineName) {
    foreach ($candidate in @("xelatex", "wkhtmltopdf", "weasyprint", "tectonic")) {
        if (Get-Command $candidate -ErrorAction SilentlyContinue) {
            $EngineName = $candidate
            break
        }
    }
}

if (-not (Get-Command pandoc -ErrorAction SilentlyContinue)) {
    Write-Host "pandoc not found. Install from https://pandoc.org/installing.html" -ForegroundColor Red
    exit 1
}

if (-not $EngineName) {
    Write-Host "No PDF engine found. Install one of: xelatex (MiKTeX/TeX Live), wkhtmltopdf, weasyprint." -ForegroundColor Red
    exit 1
}

Write-Host "Using pandoc PDF engine: $EngineName" -ForegroundColor Cyan

if ($Watch) {
    Write-Host "Watching for .md file changes... (Ctrl+C to stop)" -ForegroundColor Cyan

    $watcher = New-Object System.IO.FileSystemWatcher
    $watcher.Path = $RepoRoot
    $watcher.Filter = "*.md"
    $watcher.IncludeSubdirectories = $true
    $watcher.EnableRaisingEvents = $true

    # Initial full conversion on first change batch, debounced
    $debounce = [System.Timers.Timer]::new(2000)
    $debounce.AutoReset = $false
    $pending = @{}

    $action = {
        $fullPath = $EventArgs.FullPath
        if (-not (Test-IsExcluded ([System.IO.FileInfo]$fullPath))) {
            $pending[$fullPath] = $true
        }
    }

    Register-ObjectEvent $watcher "Changed" -Action $action | Out-Null
    Register-ObjectEvent $watcher "Created" -Action $action | Out-Null

    $debounce.Add_Tick({
        $files = $pending.Keys | ForEach-Object { Get-Item $_ -ErrorAction SilentlyContinue } |
            Where-Object { $_ -and -not (Test-IsExcluded $_) }
        $pending.Clear()
        $converted = 0
        foreach ($f in $files) {
            if (Convert-MdToPdf -MdFile $f -Force:$Force) { $converted++ }
        }
        if ($converted -gt 0) {
            Write-Host "Regenerated $converted PDF file(s)" -ForegroundColor Cyan
        }
    })
    $debounce.Start()

    try {
        while ($true) {
            Start-Sleep -Milliseconds 500
        }
    } finally {
        $watcher.EnableRaisingEvents = $false
        $watcher.Dispose()
        $debounce.Stop()
        $debounce.Dispose()
    }
} else {
    # One-shot mode: convert all .md files
    $mdFiles = Get-MarkdownFiles
    Write-Host "Found $($mdFiles.Count) Markdown file(s)" -ForegroundColor Cyan

    $converted = 0
    $skipped = 0
    foreach ($md in $mdFiles) {
        if (Convert-MdToPdf -MdFile $md -Force:$Force) {
            $converted++
        } else {
            $skipped++
        }
    }

    Write-Host ""
    Write-Host "Done. Converted: $converted, Up to date/failed: $skipped" -ForegroundColor Green
}