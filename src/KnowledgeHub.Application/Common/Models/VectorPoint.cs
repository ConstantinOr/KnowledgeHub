namespace KnowledgeHub.Application.Common.Models;

public sealed record VectorPoint(
    string Id,
    float[] Embedding,
    Dictionary<string, object> Payload);
