# Reciprocal Rank Fusion for Hybrid Search

## Introduction

Reciprocal Rank Fusion (RRF) is a method for combining results from multiple retrieval strategies. It is widely used in information retrieval and RAG systems.

## The Algorithm

Given two ranked lists of documents:

```
RRF(d) = Σ 1 / (k + rank_i(d))
```

Where:
- `d` is a document
- `k` is a constant (typically 60)
- `rank_i(d)` is the rank of document `d` in list `i`

## Example

List A: [doc1, doc2, doc3]
List B: [doc2, doc3, doc1]

RRF scores:
- doc1: 1/(60+1) + 1/(60+3) = 0.0164
- doc2: 1/(60+2) + 1/(60+1) = 0.0328
- doc3: 1/(60+3) + 1/(60+2) = 0.0328

## Implementation in C#

```csharp
public static IEnumerable<T> ReciprocalRankFusion<T>(
    IEnumerable<T> listA,
    IEnumerable<T> listB,
    int k = 60)
{
    var scores = new Dictionary<T, double>();
    
    foreach (var (item, rank) in listA.Select((item, i) => (item, i)))
        scores[item] = scores.GetValueOrDefault(item) + 1.0 / (k + rank + 1);
    
    foreach (var (item, rank) in listB.Select((item, i) => (item, i)))
        scores[item] = scores.GetValueOrDefault(item) + 1.0 / (k + rank + 1);
    
    return scores.OrderByDescending(x => x.Value).Select(x => x.Key);
}
```

## Tuning

- `k=60` is the default and works well in most cases
- Lower values (e.g., k=30) give more weight to top-ranked results
- Higher values (e.g., k=100) make the fusion more uniform
