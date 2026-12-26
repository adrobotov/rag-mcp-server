# Embedding Models Comparison

## Overview

Embedding models convert text into dense vector representations. The choice of model significantly impacts search quality.

## Models Tested

### nomic-embed-text

- Parameters: 137M
- Dimensionality: 768
- Max tokens: 8192
- License: Apache 2.0
- Best for: General-purpose English and Russian text

```bash
ollama pull nomic-embed-text
```

### bge-m3

- Parameters: 568M
- Dimensionality: 1024
- Max tokens: 8192
- License: MIT
- Best for: Multilingual, long documents

```bash
ollama pull bge-m3
```

### gte-small

- Parameters: 33M
- Dimensionality: 384
- Max tokens:512
- License: MIT
- Best for: Fast, resource-constrained environments

```bash
ollama pull gte-small
```

## Benchmarks

On MTEB Russian benchmark:
- nomic-embed-text: 62.3 STS, 58.1 Retrieval
- bge-m3: 65.1 STS, 61.4 Retrieval
- gte-small: 55.8 STS, 52.3 Retrieval

On MTEB English benchmark:
- nomic-embed-text: 61.5 STS, 57.8 Retrieval
- bge-m3: 64.2 STS, 60.9 Retrieval
- gte-small: 54.9 STS, 51.7 Retrieval

## Choosing a Model

Consider these factors:
1. **Language** — some models are better for specific languages
2. **Dimensionality** — higher dimensions improve accuracy but use more storage
3. **Speed** — smaller models are faster to generate embeddings
4. **Context length** — longer context allows better document understanding
