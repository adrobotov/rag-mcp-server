# Glossary

Definitions of terms used in the RAG MCP Server project.

## A

**API (Application Programming Interface)**
A set of definitions and protocols for building and integrating application software.

**Authentication**
The process of verifying who a user is.

## C

**Chunk**
A piece of a document that is embedded and searched as a single unit. Documents are split into chunks for indexing and retrieval.

**Chunk Size**
The maximum size of a text chunk in characters. Configurable via `RAG_CHUNK_SIZE`.

**Chunk Overlap**
The number of characters that overlap between consecutive chunks. Helps maintain context across chunk boundaries. Configurable via `RAG_CHUNK_OVERLAP`.

**CORS (Cross-Origin Resource Sharing)**
A mechanism that allows restricted resources on a web page to be requested from another domain outside the domain from which the first resource was served.

## D

**Document**
A source file that has been processed and indexed into the knowledge base.

**DocType**
The type of document (md, pdf, docx, txt, html).

## E

**Embedding**
A numerical vector representation of text that captures semantic meaning. Used for similarity search.

**Embedding Model**
The machine learning model used to generate embeddings (e.g., nomic-embed-text).

**Embedding Cache**
An LRU (Least Recently Used) cache that stores previously computed embeddings to avoid recomputation.

## F

**Full-Text Search (FTS)**
A search technique for finding text files or files in a database with documents containing the search terms. PostgreSQL provides native FTS capabilities.

## H

**HNSW (Hierarchical Navigable Small World)**
A graph-based indexing algorithm for approximate nearest neighbor search. Used by pgvector for efficient vector similarity search.

**Hybrid Search**
A search approach that combines multiple search techniques (vector similarity + full-text search) to improve results.

## I

**Index**
A data structure that improves the speed of data retrieval operations on a database table.

**Indexing**
The process of processing documents, generating embeddings, and storing them in the database for search.

## M

**MCP (Model Context Protocol)**
A protocol for communicating with AI models and tools. The RAG MCP Server implements MCP over stdio transport.

**Metadata**
Additional information about a document (path, size, dates, frontmatter) stored in a JSONB column.

**Multi-Tenant**
An architecture pattern where multiple users or organizations share the same infrastructure but have isolated data.

## N

**Namespace**
A logical grouping for multi-tenant isolation. Each namespace gets its own database schema.

## P

**pgvector**
A PostgreSQL extension that provides vector similarity search capabilities.

**PostgreSQL**
An open-source relational database system. Used as the primary data store for the RAG server.

## R

**RAG (Retrieval Augmented Generation)**
A technique that combines information retrieval with text generation to improve AI model responses.

**Reciprocal Rank Fusion (RRF)**
An algorithm for combining multiple ranking results into a single ranked list. Used to merge vector and full-text search results.

## S

**Search Filter**
Criteria for filtering search results (tag, date range, path prefix).

**Similarity Search**
A search technique that finds objects similar to a query object, typically using vector embeddings.

**Stdio Transport**
A communication method where data is exchanged through standard input/output streams.

## T

**TSVector**
PostgreSQL's data type for full-text search. Stores preprocessed text for efficient searching.

**TSQUERY**
PostgreSQL's data type for full-text search queries.

## V

**Vector**
A numerical array representing the embedding of text. Used for similarity search.

**Vector Similarity**
A measure of how similar two vectors are, typically using cosine similarity or Euclidean distance.

## W

**Web API**
A RESTful HTTP interface for accessing the RAG server functionality.

## Common Abbreviations

- **API** - Application Programming Interface
- **CORS** - Cross-Origin Resource Sharing
- **FTS** - Full-Text Search
- **HNSW** - Hierarchical Navigable Small World
- **HTTP** - HyperText Transfer Protocol
- **JSON** - JavaScript Object Notation
- **MCP** - Model Context Protocol
- **RRF** - Reciprocal Rank Fusion
- **SDK** - Software Development Kit
- **SQL** - Structured Query Language
- **TSV** - Text Separated Values (or TSVector in PostgreSQL context)

## See Also

- [Architecture](ARCHITECTURE.md) - System architecture
- [API Reference](API_REFERENCE.md) - Complete API documentation
- [Getting Started](GETTING_STARTED.md) - Quick start guide