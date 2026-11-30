namespace KnowledgeHub.Application.Abstractions.VectorSearch;

public interface IChatCompletionService
{
    Task<string> CompleteAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct);
}
