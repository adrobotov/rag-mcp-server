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

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.MapControllers();

app.MapGet("/", () => "RAG MCP Server Web API - See /swagger for documentation");

app.Run();