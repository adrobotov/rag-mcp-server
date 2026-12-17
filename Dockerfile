# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files
COPY MCPserver.csproj ./
COPY Core/RagServer.Core.csproj Core/
RUN dotnet restore

# Copy source code
COPY . .

# Build and publish
RUN dotnet publish MCPserver.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app

# Copy published application
COPY --from=build /app/publish .

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV RAG_PG_CONNECTION=""
ENV RAG_OLLAMA_URL=http://host.docker.internal:11434

# Expose port (for future HTTP API if needed)
EXPOSE 8080

# Entry point
ENTRYPOINT ["dotnet", "MCPserver.dll"]