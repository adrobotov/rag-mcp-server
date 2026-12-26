# Vector Search with pgvector

## Overview

pgvector is an open-source vector similarity search for PostgreSQL. It supports:
- L2 distance
- Inner product
- Cosine distance
- L1 distance

## Installation

```bash
# On Ubuntu/Debian
sudo apt install postgresql-16-pgvector

# From source
git clone https://github.com/pgvector/pgvector.git
cd pgvector
make
sudo make install
```

## Creating a vector index

```sql
CREATE TABLE items (id serial primary key, embedding vector(3));
CREATE INDEX ON items USING hnsw (embedding vector_cosine_ops);
```

## Querying

```sql
SELECT * FROM items ORDER BY embedding <-> '[3,1,2]' LIMIT 5;
```

## Performance tips

- Use HNSW for large datasets with billions of vectors
- Use IVFFlat for smaller datasets
- Set `hnsw.m` and `hnsw.ef_construction` appropriately
- Monitor `hnsw.ef_search` at query time
