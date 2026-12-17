# GitHub Actions Node 20 Deprecation - RESOLVED [OK]

## Problem
GitHub deprecated Node 20 on Actions runners (announcement: September 19, 2025). The workflow was generating deprecation warnings.

## Solution Applied

### 1. Updated GitHub Actions to Latest Versions
- `actions/checkout`: v4 → **v7**
- `actions/setup-dotnet`: v4 → **v6**

### 2. Enabled Node 24 Explicitly
Added environment variable to workflow:
```yaml
env:
  FORCE_JAVASCRIPT_ACTIONS_TO_NODE24: 'true'
```

This opts into Node 24 ahead of the runner default migration (which happens June 16, 2026).

## Changes Made

**File**: `.github/workflows/ci.yml`

```yaml
env:
  # Opt into Node 24 for JavaScript-based actions ahead of the runner default
  # migration (GitHub deprecated Node 20 on actions runners).
  # See: https://github.blog/changelog/2025-09-19-deprecation-of-node-20-on-github-actions-runners/
  FORCE_JAVASCRIPT_ACTIONS_TO_NODE24: 'true'

jobs:
  build-and-test:
    # ... rest of workflow ...
    steps:
      - uses: actions/checkout@v7  # Updated from v4
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v6  # Updated from v4
```

## Result

[OK] **CI Status**: 🟢 Passing (Windows + Ubuntu)  
[OK] **Warnings**: 0 (Node 20 deprecation warning eliminated)  
[OK] **Tests**: 31/31 passing  
[OK] **Build Time**: ~1-2 minutes  

## Timeline from GitHub Blog

- **September 19, 2025**: Node 20 deprecation announced
- **June 16, 2026**: Runners switch to Node 24 by default
- **September 23, 2026**: Node 20 removal (final date)

## Best Practice Applied

Following GitHub's recommendation:
> "For Actions users: Update your workflows with latest versions of the actions that run on Node24"

This workflow now:
- Uses the latest stable action versions (v7, v6)
- Explicitly opts into Node 24 via environment variable
- Will work seamlessly when runners migrate to Node 24 by default

## Verification

The CI run completed successfully with **zero annotations**:
- No Node 20 deprecation warnings
- All steps passed on both platforms
- No errors or warnings from actions

---

**Commit**: 15abbed  
**Status**: [OK] RESOLVED  
**Repository**: https://github.com/adrobotov/rag-mcp-server
