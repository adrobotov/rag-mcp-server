#!/usr/bin/env bash

# Get version from git tags
# Returns the latest git tag version or a fallback version

set -e

USE_TAG_PREFIX=false

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --use-tag-prefix)
            USE_TAG_PREFIX=true
            shift
            ;;
        *)
            echo "Unknown option: $1"
            exit 1
            ;;
    esac
done

function get_git_version() {
    # Try to get the latest tag
    local latest_tag=$(git describe --tags --abbrev=0 2>/dev/null || echo "")
    
    if [[ $? -eq 0 && -n "$latest_tag" ]]; then
        if [[ "$USE_TAG_PREFIX" == true ]]; then
            echo "$latest_tag"
        else
            # Remove 'v' prefix if present
            echo "$latest_tag" | sed 's/^v//'
        fi
    else
        # No tags found, use commit hash
        local commit_hash=$(git rev-parse --short HEAD 2>/dev/null || echo "")
        if [[ $? -eq 0 && -n "$commit_hash" ]]; then
            echo "0.0.0-$commit_hash"
        else
            # Fallback to default version
            echo "0.1.0-beta"
        fi
    fi
}

# Get version
VERSION=$(get_git_version)

# Output version
echo "$VERSION"