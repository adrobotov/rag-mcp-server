#!/usr/bin/env bash

# RAG MCP Server - Markdown to PDF converter
# Converts all Markdown files in the repository to PDF using pandoc.
# Supports watch mode for automatic regeneration on file changes.

set -e

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
DIM='\033[2m'
NC='\033[0m'

# Options
WATCH=false
FORCE=false
ENGINE=""

# Directories excluded from scanning
EXCLUDE_DIRS=("bin" "obj" ".git" ".vs" ".vscode" "node_modules" "TestResults" "BenchmarkDotNet.Artifacts" ".data" ".testdata" "testdata")

# Print usage
print_usage() {
    cat << EOF
Usage: $0 [OPTIONS]

Converts Markdown files to PDF using pandoc.

OPTIONS:
    --watch       Watch for .md file changes and regenerate PDFs automatically
    --force       Regenerate PDFs even if they are up to date
    --engine NAME Pandoc PDF engine (xelatex, wkhtmltopdf, weasyprint, tectonic)
    --help        Show this help message

EXAMPLES:
    $0              # Convert all changed/missing files
    $0 --force      # Convert all files
    $0 --watch      # Watch and convert on change
EOF
}

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --watch)
            WATCH=true
            shift
            ;;
        --force)
            FORCE=true
            shift
            ;;
        --engine)
            ENGINE="$2"
            shift 2
            ;;
        --help)
            print_usage
            exit 0
            ;;
        *)
            echo -e "${RED}Unknown option: $1${NC}"
            print_usage
            exit 1
            ;;
    esac
done

# Check pandoc
if ! command -v pandoc &> /dev/null; then
    echo -e "${RED}pandoc not found. Install from https://pandoc.org/installing.html${NC}"
    exit 1
fi

# Resolve PDF engine
if [[ -z "$ENGINE" ]]; then
    for candidate in xelatex wkhtmltopdf weasyprint tectonic; do
        if command -v "$candidate" &> /dev/null; then
            ENGINE="$candidate"
            break
        fi
    done
fi

if [[ -z "$ENGINE" ]]; then
    echo -e "${RED}No PDF engine found. Install one of: xelatex (TeX Live), wkhtmltopdf, weasyprint.${NC}"
    exit 1
fi

echo -e "${CYAN}Using pandoc PDF engine: $ENGINE${NC}"

# Check if a path is excluded
is_excluded() {
    local file="$1"
    local relative="${file#$REPO_ROOT/}"
    for pattern in "${EXCLUDE_DIRS[@]}"; do
        case "/$relative/" in
            */$pattern/*|/$pattern/*)
                return 0
                ;;
        esac
    done
    return 1
}

# Convert a single markdown file to PDF
convert_file() {
    local md_file="$1"
    local pdf_file="${md_file%.md}.pdf"
    local relative="${md_file#$REPO_ROOT/}"

    # Skip if PDF is newer than MD and not forcing
    if [[ -f "$pdf_file" && "$FORCE" != true ]]; then
        if [[ "$pdf_file" -nt "$md_file" ]]; then
            echo -e "  ${DIM}= $relative (up to date)${NC}"
            return 1
        fi
    fi

    if pandoc "$md_file" \
        -o "$pdf_file" \
        --pdf-engine="$ENGINE" \
        --metadata "title=$(basename "${md_file%.md}")" \
        --toc \
        --standalone \
        -V geometry:margin=2cm \
        -V fontsize=11pt \
        -V mainfont="Segoe UI" 2>/dev/null; then
        echo -e "  ${GREEN}✓ $relative -> PDF${NC}"
        return 0
    else
        echo -e "  ${RED}✗ $relative (pandoc failed)${NC}"
        return 1
    fi
}

# Find all markdown files
find_md_files() {
    find "$REPO_ROOT" -name "*.md" -type f \
        -not -path "*/bin/*" \
        -not -path "*/obj/*" \
        -not -path "*/.git/*" \
        -not -path "*/node_modules/*" \
        -not -path "*/TestResults/*" \
        -not -path "*/BenchmarkDotNet.Artifacts/*" \
        -not -path "*/.data/*" \
        -not -path "*/.testdata/*" \
        -not -path "*/testdata/*" \
        2>/dev/null | sort
}

if [[ "$WATCH" == true ]]; then
    echo -e "${CYAN}Watching for .md file changes... (Ctrl+C to stop)${NC}"

    # Use fswatch if available, otherwise poll
    if command -v fswatch &> /dev/null; then
        fswatch -r -e "*.md" -i ".*" "$REPO_ROOT" | while read -r changed_file; do
            if ! is_excluded "$changed_file"; then
                convert_file "$changed_file" || true
            fi
        done
    else
        # Polling fallback: check every 2 seconds
        echo -e "${DIM}(fswatch not found, using polling mode)${NC}"
        declare -A timestamps
        while true; do
            for md_file in $(find_md_files); do
                current_mtime=$(stat -c %Y "$md_file" 2>/dev/null || stat -f %m "$md_file" 2>/dev/null || echo 0)
                if [[ -z "${timestamps[$md_file]}" || "${timestamps[$md_file]}" != "$current_mtime" ]]; then
                    if [[ -n "${timestamps[$md_file]}" ]]; then
                        convert_file "$md_file" || true
                    fi
                    timestamps[$md_file]="$current_mtime"
                fi
            done
            sleep 2
        done
    fi
else
    # One-shot mode
    md_files=($(find_md_files))
    echo -e "${CYAN}Found ${#md_files[@]} Markdown file(s)${NC}"

    converted=0
    skipped=0
    for md_file in "${md_files[@]}"; do
        if convert_file "$md_file"; then
            ((converted++)) || true
        else
            ((skipped++)) || true
        fi
    done

    echo ""
    echo -e "${GREEN}Done. Converted: $converted, Up to date/failed: $skipped${NC}"
fi