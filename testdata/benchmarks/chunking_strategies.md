# Text Chunking Strategies for RAG

## Why Chunking Matters

Text chunking determines how documents are split before embedding. The strategy affects:
- Search accuracy
- Context preservation
- Token usage and cost
- Indexing speed

## Common Strategies

### Fixed-size chunking

Split text into chunks of N tokens with optional overlap.

```
Chunk 1: [tokens 0-511]
Chunk 2: [tokens 350-861]  # 150 token overlap
Chunk 3: [tokens 700-1211]
```

**Pros:** Simple, fast
**Cons:** May split sentences, loses semantic boundaries

### Heading-aware chunking

Use document headings to create semantically meaningful chunks.

```
# Introduction
[content about introduction]

# Methodology
[content about methodology]
```

**Pros:** Preserves context, better search relevance
**Cons:** Requires structured documents

### Paragraph-based chunking

Split at paragraph boundaries, merge small paragraphs up to N tokens.

**Pros:** Respects natural text boundaries
**Cons:** May produce very large or very small chunks

## Recommended Parameters

For English text:
- Chunk size: 512-1024 tokens
- Overlap: 10-15% of chunk size

For Russian text:
- Chunk size: 384-768 tokens (Russian words are longer on average)
- Overlap: 15-20% of chunk size
