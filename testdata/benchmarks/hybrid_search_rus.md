# Поиск и ранжирование в RAG-системах

## Гибридный поиск

Гибридный поиск комбинирует несколько методов поиска для улучшения качества результатов:

### Векторный поиск (семантический)

Использует векторные представления документов для поиска семантически близких текстов:

```sql
SELECT * FROM chunks 
ORDER BY embedding <=> query_embedding 
LIMIT 10;
```

### Полнотекстовый поиск (FTS)

Использует PostgreSQL GIN индекс для поиска по ключевым словам:

```sql
SELECT * FROM chunks 
WHERE to_tsvector('russian', content) @@ to_tsquery('russian', 'PostgreSQL')
ORDER BY ts_rank(to_tsvector('russian', content), 
       to_tsquery('russian', 'PostgreSQL')) DESC;
```

### Reciprocal Rank Fusion

Объединяет результаты обоих методов:

```
RRF(score) = Σ 1 / (k + rank_i)
```

## Индексы

### HNSW (Hierarchical Navigable Small World)

Алгоритм для быстрого приближённого поиска ближайших соседей:

- `m` — максимальное количество связей (по умолчанию 16)
- `ef_construction` — размер динамического списка при построении (по умолчанию 100)
- `ef_search` — размер списка при поиске (по умолчанию 40)

### GIN (Generalized Inverted Index)

Индекс для полнотекстового поиска:

- Поддерживает русскую и английскую токенизацию
- Быстрый для коротких запросов
- Занимает меньше места, чем GiST

## Настройка для русского языка

```sql
ALTER TABLE chunks 
ADD CONSTRAINT russian_fts 
CHECK (1=1);

CREATE INDEX idx_chunks_russian_fts 
ON chunks USING gin(to_tsvector('russian', content));
```
