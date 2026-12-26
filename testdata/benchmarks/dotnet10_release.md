# .NET 10 Release Notes

## New Features

### Improved JSON Serialization

System.Text.Json in .NET 10 includes significant performance improvements:

- 30% faster serialization for complex objects
- Lower memory allocation during deserialization
- Better support for polymorphic types

### Enhanced Async Support

- `IAsyncEnumerable` improvements for streaming
- Better cancellation token propagation
- Reduced async state machine overhead

### Native AOT Improvements

- Better reflection support
- Improved dynamic code generation
- Smaller binary sizes

## Performance

Benchmarks show:

| Operation | .NET 9 | .NET 10 | Improvement |
|-----------|--------|---------|-------------|
| JSON serialize | 100ms | 72ms | 28% |
| HTTP request | 15ms | 11ms | 27% |
| GC pause | 5ms | 3ms | 40% |

## Migration Guide

Most applications require no code changes. Check:

1. Deprecated APIs — use recommended replacements
2. Breaking changes in reflection — verify dynamic code
3. Native AOT compatibility — run `dotnet build -p:EnableAotAnalyzer=true`
