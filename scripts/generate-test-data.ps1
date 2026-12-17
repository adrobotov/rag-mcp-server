param(
    [int]$Count = 100,
    [string]$Format = "md",
    [string]$OutputDir = ".\test-data"
)

# Generate test data for load testing
Write-Host "Generating $Count test $Format files in $OutputDir..."

if (!(Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

$random = New-Object System.Random

for ($i = 1; $i -le $Count; $i++) {
    $filename = Join-Path $OutputDir "doc_$i.$Format"
    
    switch ($Format) {
        "md" {
            $content = @"
# Document $i

## Section 1

This is test document number $i for load testing the RAG MCP server.

Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor 
incididunt ut labore et dolore magna aliqua.

## Section 2

Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut 
aliquip ex ea commodo consequat.

### Subsection

Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore 
eu fugiat nulla pariatur.

## Section 3

Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia 
deserunt mollit anim id est laborum.

---
**Tags:** test, documentation, sample
**Date:** $(Get-Date -Format "yyyy-MM-dd")
"@
            $content | Out-File -FilePath $filename -Encoding UTF8
        }
        
        "txt" {
            $content = @"
Document $i

This is a plain text test document for RAG server load testing.

Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor 
incididunt ut labore et dolore magna aliqua.

Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut 
aliquip ex ea commodo consequat.

Document ID: $i
Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
"@
            $content | Out-File -FilePath $filename -Encoding UTF8
        }
        
        default {
            Write-Warning "Unknown format: $Format. Skipping file $i"
            continue
        }
    }
    
    if ($i % 10 -eq 0) {
        Write-Progress -Activity "Generating test data" -Status "$i of $Count" -PercentComplete (($i / $Count) * 100)
    }
}

Write-Progress -Activity "Generating test data" -Completed
Write-Host "✓ Generated $Count test files in $OutputDir"
Write-Host "  Total size: $([math]::Round((Get-ChildItem $OutputDir | Measure-Object -Property Length -Sum).Sum / 1MB, 2)) MB"