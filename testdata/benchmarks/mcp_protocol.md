# MCP Protocol Overview

## Model Context Protocol

MCP is a protocol for managing context between LLM applications and external data sources. It provides:

- Standardized tool definitions
- Resource management
- Prompt templating
- Server-client communication

## Architecture

```
┌─────────────┐     MCP Protocol     ┌──────────────┐
│  LLM App    │ ◄──────────────────► │  MCP Server  │
│  (Host)     │                      │  (RagServer) │
└─────────────┘                      └──────────────┘
```

## Communication Methods

1. **Stdio** — standard input/output, for local processes
2. **HTTP SSE** — Server-Sent Events over HTTP
3. **WebSocket** — bidirectional communication

## Tools in RagServer

The RagServer MCP implementation provides:

- `rag_index` — index documents from a path
- `rag_search` — search indexed documents
- `rag_list_documents` — list all indexed documents
- `rag_delete` — delete indexed documents
- `rag_prune` — remove documents no longer on disk

## Example: Index and Search

```json
// Index documents
{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{
  "name":"rag_index",
  "arguments":{"path":"/path/to/documents"}
}}

// Search
{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{
  "name":"rag_search",
  "arguments":{"query":"PostgreSQL configuration","namespace":"default"}
}}
```
