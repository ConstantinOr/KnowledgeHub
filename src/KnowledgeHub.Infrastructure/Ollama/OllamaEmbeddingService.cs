using System.Net.Http.Json;
using System.Text.Json.Serialization;
using KnowledgeHub.Application.Abstractions.VectorSearch;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Infrastructure.Ollama;

public sealed class OllamaEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;

    public OllamaEmbeddingService(HttpClient httpClient, IOptions<OllamaOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<float[]> GenerateAsync(string text, CancellationToken ct)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "/api/embeddings",
            new EmbeddingRequest(_options.EmbeddingModel, text),
            ct);

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty embedding response from Ollama.");

        return body.Embedding;
    }

    public async Task<IReadOnlyList<float[]>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken ct)
    {
        var embeddings = new List<float[]>(texts.Count);

        foreach (var text in texts)
        {
            embeddings.Add(await GenerateAsync(text, ct));
        }

        return embeddings;
    }

    private sealed record EmbeddingRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("prompt")] string Prompt);

    private sealed record EmbeddingResponse(
        [property: JsonPropertyName("embedding")] float[] Embedding);
}
