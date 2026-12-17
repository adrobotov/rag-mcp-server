#!/usr/bin/env bash
set -euo pipefail

# Test script for running tests in Linux container
# Usage: docker run --rm -v "${PWD}:/workspace" -w /workspace mcr.microsoft.com/dotnet/sdk:10.0 bash /workspace/test-in-linux.sh

VERSION="0.1.0"
TEST_RESULTS_DIR="/workspace/TestResults"

echo "=========================================="
echo "Running tests in Linux container"
echo "Version: $VERSION"
echo "=========================================="
echo ""

# Setup PostgreSQL with pgvector
echo "Starting PostgreSQL with pgvector..."
docker run -d \
    --name postgres-test \
    -e POSTGRES_DB=vectors \
    -e POSTGRES_USER=postgres \
    -e POSTGRES_PASSWORD=postgres \
    -p 5432:5432 \
    pgvector/pgvector:pg16

# Wait for PostgreSQL to be ready
echo "Waiting for PostgreSQL..."
for i in {1..30}; do
    if docker exec postgres-test pg_isready -U postgres > /dev/null 2>&1; then
        echo "✓ PostgreSQL is ready"
        break
    fi
    echo "Waiting for PostgreSQL... ($i/30)"
    sleep 2
done

# Verify PostgreSQL connection
echo "Verifying PostgreSQL connection..."
docker exec postgres-test psql -U postgres -d vectors -c "CREATE EXTENSION IF NOT EXISTS vector;" > /dev/null 2>&1
echo "✓ pgvector extension enabled"

# Restore dependencies
echo ""
echo "Restoring dependencies..."
dotnet restore RagServer.slnx --property WarningLevel=0 --property NoWarn=NU1903

# Build
echo ""
echo "Building..."
dotnet build RagServer.slnx --configuration Release --no-restore --property WarningLevel=0 --property NoWarn=NU1903

# Run tests
echo ""
echo "Running tests..."
mkdir -p "$TEST_RESULTS_DIR"

dotnet test RagServer.slnx \
    --configuration Release \
    --no-build \
    --verbosity normal \
    --filter "FullyQualifiedName!~Docker" \
    --logger trx \
    --results-directory "$TEST_RESULTS_DIR" \
    --property WarningLevel=0 \
    --property NoWarn=NU1903

TEST_EXIT_CODE=$?

# Cleanup
echo ""
echo "Cleaning up..."
docker stop postgres-test > /dev/null 2>&1
docker rm postgres-test > /dev/null 2>&1

echo ""
echo "=========================================="
if [ $TEST_EXIT_CODE -eq 0 ]; then
    echo "✓ All tests passed!"
else
    echo "✗ Some tests failed (exit code: $TEST_EXIT_CODE)"
fi
echo "=========================================="

exit $TEST_EXIT_CODE
