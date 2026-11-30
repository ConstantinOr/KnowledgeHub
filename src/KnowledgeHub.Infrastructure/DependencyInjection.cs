using KnowledgeHub.Application.Abstractions.Chunking;
using KnowledgeHub.Application.Abstractions.Documents;
using KnowledgeHub.Application.Abstractions.VectorSearch;
using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Infrastructure.Chunking;
using KnowledgeHub.Infrastructure.Documents;
using KnowledgeHub.Infrastructure.Ollama;
using KnowledgeHub.Infrastructure.Parsing;
using KnowledgeHub.Infrastructure.Qdrant;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qdrant.Client;

namespace KnowledgeHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<QdrantOptions>(configuration.GetSection(QdrantOptions.SectionName));
        services.Configure<OllamaOptions>(configuration.GetSection(OllamaOptions.SectionName));
        services.Configure<ChunkingOptions>(configuration.GetSection(ChunkingOptions.SectionName));

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<QdrantOptions>>().Value;
            return string.IsNullOrWhiteSpace(options.ApiKey)
                ? new QdrantClient(options.Host, options.Port, options.UseTls)
                : new QdrantClient(options.Host, options.Port, options.UseTls, options.ApiKey);
        });

        services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>((sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OllamaOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        services.AddHttpClient<IChatCompletionService, OllamaChatCompletionService>((sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OllamaOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        services.AddSingleton<IVectorStore, QdrantVectorStore>();
        services.AddSingleton<ITextChunker, OverlappingTextChunker>();
        services.AddSingleton<PlainTextDocumentExtractor>();
        services.AddSingleton<PdfDocumentExtractor>();
        services.AddSingleton<IDocumentTextExtractor>(sp =>
            new DocumentTextExtractor(
            [
                sp.GetRequiredService<PlainTextDocumentExtractor>(),
                sp.GetRequiredService<PdfDocumentExtractor>()
            ]));
        services.AddScoped<IDocumentIngestService, DocumentIngestService>();
        services.AddScoped<IRagQueryService, RagQueryService>();

        return services;
    }
}
