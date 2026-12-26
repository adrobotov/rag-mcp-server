using System.Net;
using System.Security.Cryptography;
using System.Text;
using Npgsql;
using Microsoft.OpenApi.Models;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure services
var options = RagOptions.FromEnvironment();
builder.Services.AddSingleton(options);
builder.Services.AddSingleton<RagDatabase>();
builder.Services.AddSingleton<EmbeddingService>();
builder.Services.AddSingleton<RagSchemaInitializer>();
builder.Services.AddSingleton<MetricsService>();
builder.Services.AddSingleton<IndexerService>();
builder.Services.AddSingleton<SearchService>();

// Add controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "RAG MCP Server API",
        Version = "v1",
        Description = "Web API for RAG knowledge base search and management"
    });
});

var allowedOrigins = (builder.Configuration["RAG_HTTP_ALLOWED_ORIGINS"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader()));

var apiKey = builder.Configuration["RAG_HTTP_API_KEY"];
var expectedKey = string.IsNullOrWhiteSpace(apiKey) ? null : Encoding.UTF8.GetBytes(apiKey);
if (expectedKey is not null && options.AllowedRoots.Count == 0)
    throw new InvalidOperationException("Set RAG_ALLOWED_ROOTS to enable authenticated HTTP access.");

var app = builder.Build();

app.UseCors();
app.Use(async (context, next) =>
{
    if (expectedKey is null)
    {
        if (context.Connection.RemoteIpAddress is not { } address || !IPAddress.IsLoopback(address))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    else if (!context.Request.Headers.TryGetValue("X-Rag-Api-Key", out var supplied) ||
             supplied.Count != 1 ||
             !CryptographicOperations.FixedTimeEquals(expectedKey, Encoding.UTF8.GetBytes(supplied.ToString())))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    await next(context);
});

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.MapGet("/", () => "RAG MCP Server Web API - See /swagger for documentation");

app.MapGet("/health/live", () => Results.Ok());

app.MapGet("/health/ready", async (
    RagDatabase database, EmbeddingService embeddings, ILogger<Program> logger, CancellationToken ct) =>
{
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
    timeout.CancelAfter(TimeSpan.FromSeconds(5));
    try
    {
        await using var connection = await database.DataSource.OpenConnectionAsync(timeout.Token);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync(timeout.Token);
        await embeddings.GetDimensionsAsync(timeout.Token);
        return Results.Ok();
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
        logger.LogWarning(ex, "Readiness check failed");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

/// <summary>
/// Exposes the Program class for WebApplicationFactory in integration tests.
/// </summary>
public partial class Program { }