#Requires -Version 5.1
<#
.SYNOPSIS
    Gets the current version from git tags.
.DESCRIPTION
    This script extracts the version from git tags for use in builds and deployments.
.OUTPUTS
    Version string (e.g., v1.0.0 or latest if no tags found)
.EXAMPLE
    .\get-version.ps1
    .\get-version.ps1 -UseTagPrefix
#>

[CmdletBinding()]
param(
    [switch]$UseTagPrefix
)

$ErrorActionPreference = "Stop"

function Get-GitVersion {
    try {
        # Try to get the latest tag
        $latestTag = git describe --tags --abbrev=0 2>$null
        
        if ($LASTEXITCODE -eq 0 -and $latestTag) {
            if ($UseTagPrefix) {
                return $latestTag
            } else {
                # Remove 'v' prefix if present
                return $latestTag -replace '^v', ''
            }
        } else {
            # No tags found, use commit hash
            $commitHash = git rev-parse --short HEAD 2>$null
            if ($LASTEXITCODE -eq 0 -and $commitHash) {
                return "0.0.0-$commitHash"
            }
        }
    } catch {
        # Git not available or not a git repo
    }
    
    # Fallback to default version
    return "0.1.0-beta"
}

# Get version
$version = Get-GitVersion

# Output version
Write-Output $version