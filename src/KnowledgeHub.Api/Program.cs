using KnowledgeHub.Application.Abstractions.Documents;
using KnowledgeHub.Application.Abstractions.VectorSearch;
using KnowledgeHub.Application.Documents;
using KnowledgeHub.Domain.Documents;
using KnowledgeHub.Infrastructure;
using Microsoft.AspNetCore.Http.Features;

const long MaxUploadBytes = 100L * 1024 * 1024; // 100 MB

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = MaxUploadBytes;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = MaxUploadBytes;
});

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseHttpsRedirection();

using (var scope = app.Services.CreateScope())
{
    var vectorStore = scope.ServiceProvider.GetRequiredService<IVectorStore>();
    await vectorStore.CreateCollectionIfNotExistsAsync(CancellationToken.None);
}

app.MapPost("/api/documents", async (
    HttpRequest httpRequest,
    IDocumentIngestService ingestService,
    IDocumentTextExtractor textExtractor,
    CancellationToken ct) =>
{
    if (!httpRequest.HasFormContentType)
    {
        return Results.BadRequest("Expected multipart/form-data.");
    }

    var form = await httpRequest.ReadFormAsync(ct);
    var file = form.Files.GetFile("file");
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest("file is required.");
    }

    if (!textExtractor.CanExtract(file.FileName, file.ContentType))
    {
        return Results.BadRequest("Only .txt, .md, and .pdf files are supported.");
    }

    var tenantId = form["tenantId"].ToString();
    if (string.IsNullOrWhiteSpace(tenantId))
    {
        return Results.BadRequest("tenantId is required.");
    }

    var documentName = form["documentName"].ToString();
    if (string.IsNullOrWhiteSpace(documentName))
    {
        documentName = file.FileName;
    }

    var allowedRoles = ParseCsv(form["allowedRoles"].ToString());
    var allowedUserIds = ParseCsv(form["allowedUserIds"].ToString());

    await using var stream = file.OpenReadStream();
    string content;
    try
    {
        content = await textExtractor.ExtractAsync(stream, file.FileName, ct);
    }
    catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
    {
        return Results.BadRequest(ex.Message);
    }

    if (string.IsNullOrWhiteSpace(content))
    {
        return Results.BadRequest("Document has no extractable text.");
    }

    var result = await ingestService.IngestAsync(
        new DocumentIngestRequest(
            documentName,
            content,
            new ChunkAccessMetadata(tenantId, allowedRoles, allowedUserIds)),
        ct);

    return Results.Ok(result);
})
.DisableAntiforgery()
.WithName("IngestDocument");

app.MapPost("/api/search", async (
    SearchRequest body,
    IRagQueryService rag,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(body.Query) || string.IsNullOrWhiteSpace(body.TenantId))
    {
        return Results.BadRequest("query and tenantId are required.");
    }

    var hits = await rag.SearchAsync(
        new RagQueryRequest(
            body.Query,
            body.TenantId,
            body.UserId,
            body.Roles,
            body.Limit <= 0 ? 5 : body.Limit),
        ct);

    return Results.Ok(hits);
})
.WithName("Search");

app.MapPost("/api/rag/query", async (
    SearchRequest body,
    IRagQueryService rag,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(body.Query) || string.IsNullOrWhiteSpace(body.TenantId))
    {
        return Results.BadRequest("query and tenantId are required.");
    }

    var result = await rag.QueryAsync(
        new RagQueryRequest(
            body.Query,
            body.TenantId,
            body.UserId,
            body.Roles,
            body.Limit <= 0 ? 5 : body.Limit),
        ct);

    return Results.Ok(result);
})
.WithName("RagQuery");

app.Run();

static IReadOnlyList<string> ParseCsv(string? value) =>
    string.IsNullOrWhiteSpace(value)
        ? []
        : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

internal sealed record SearchRequest(
    string Query,
    string TenantId,
    string? UserId = null,
    IReadOnlyList<string>? Roles = null,
    int Limit = 5);
