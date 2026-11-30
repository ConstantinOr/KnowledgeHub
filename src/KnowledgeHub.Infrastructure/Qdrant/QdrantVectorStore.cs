using KnowledgeHub.Application.Abstractions.VectorSearch;
using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Domain.Documents;
using Microsoft.Extensions.Options;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;

namespace KnowledgeHub.Infrastructure.Qdrant;

public sealed class QdrantVectorStore : IVectorStore
{
    private readonly QdrantClient _client;
    private readonly QdrantOptions _options;

    public QdrantVectorStore(QdrantClient client, IOptions<QdrantOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task CreateCollectionIfNotExistsAsync(CancellationToken ct)
    {
        if (await _client.CollectionExistsAsync(_options.CollectionName, ct))
        {
            return;
        }

        await _client.CreateCollectionAsync(
            _options.CollectionName,
            new VectorParams
            {
                Size = _options.VectorSize,
                Distance = ParseDistance(_options.Distance)
            },
            cancellationToken: ct);

        await CreatePayloadIndexesAsync(ct);
    }

    public Task UpsertAsync(
        string id,
        float[] embedding,
        Dictionary<string, object> payload,
        CancellationToken ct)
    {
        var point = new VectorPoint(id, embedding, payload);
        return UpsertBatchAsync([point], ct);
    }

    public async Task UpsertBatchAsync(
        IReadOnlyList<VectorPoint> points,
        CancellationToken ct)
    {
        if (points.Count == 0)
        {
            return;
        }

        var structs = points.Select(ToPointStruct).ToList();
        await _client.UpsertAsync(_options.CollectionName, structs, cancellationToken: ct);
    }

    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        float[] embedding,
        int limit,
        VectorSearchFilter? filter,
        CancellationToken ct)
    {
        var qdrantFilter = BuildFilter(filter);

        var hits = await _client.SearchAsync(
            _options.CollectionName,
            embedding,
            filter: qdrantFilter,
            limit: (ulong)Math.Max(limit, 1),
            payloadSelector: true,
            cancellationToken: ct);

        return hits.Select(MapHit).ToList();
    }

    private async Task CreatePayloadIndexesAsync(CancellationToken ct)
    {
        string[] keywordFields =
        [
            ChunkPayloadKeys.TenantId,
            ChunkPayloadKeys.DocumentId,
            ChunkPayloadKeys.AllowedRoles,
            ChunkPayloadKeys.AllowedUserIds
        ];

        foreach (var field in keywordFields)
        {
            await _client.CreatePayloadIndexAsync(
                _options.CollectionName,
                field,
                PayloadSchemaType.Keyword,
                cancellationToken: ct);
        }
    }

    private static Filter? BuildFilter(VectorSearchFilter? filter)
    {
        if (filter is null)
        {
            return null;
        }

        var accessShould = new List<Condition>
        {
            Filter(
                IsEmpty(ChunkPayloadKeys.AllowedRoles) &
                IsEmpty(ChunkPayloadKeys.AllowedUserIds))
        };

        if (!string.IsNullOrWhiteSpace(filter.UserId))
        {
            accessShould.Add(MatchKeyword(ChunkPayloadKeys.AllowedUserIds, filter.UserId));
        }

        if (filter.Roles is { Count: > 0 })
        {
            foreach (var role in filter.Roles.Where(r => !string.IsNullOrWhiteSpace(r)))
            {
                accessShould.Add(MatchKeyword(ChunkPayloadKeys.AllowedRoles, role));
            }
        }

        var accessFilter = new Filter { MinShould = new MinShould { MinCount = 1 } };
        accessFilter.Should.AddRange(accessShould);

        var combined = new Filter();
        combined.Must.Add(MatchKeyword(ChunkPayloadKeys.TenantId, filter.TenantId));
        combined.Must.Add(Filter(accessFilter));
        return combined;
    }

    private static PointStruct ToPointStruct(VectorPoint point)
    {
        if (!Guid.TryParse(point.Id, out var guid))
        {
            throw new ArgumentException($"Point id must be a GUID: {point.Id}", nameof(point));
        }

        var pointStruct = new PointStruct
        {
            Id = guid,
            Vectors = point.Embedding
        };

        foreach (var (key, value) in point.Payload)
        {
            pointStruct.Payload[key] = ToValue(value);
        }

        return pointStruct;
    }

    private static Value ToValue(object value) =>
        value switch
        {
            null => new Value { NullValue = NullValue.NullValue },
            string s => s,
            int i => i,
            long l => l,
            float f => f,
            double d => d,
            bool b => b,
            DateTimeOffset dto => dto.UtcDateTime.ToString("O"),
            DateTime dt => DateTime.SpecifyKind(dt, DateTimeKind.Utc).ToString("O"),
            IEnumerable<string> strings => new Value
            {
                ListValue = new ListValue
                {
                    Values = { strings.Select(s => (Value)s) }
                }
            },
            _ => value.ToString() ?? string.Empty
        };

    private static VectorSearchResult MapHit(ScoredPoint hit)
    {
        var payload = hit.Payload;

        return new VectorSearchResult(
            Id: hit.Id.Uuid,
            Score: hit.Score,
            Content: GetString(payload, ChunkPayloadKeys.Content),
            DocumentId: GetString(payload, ChunkPayloadKeys.DocumentId),
            DocumentName: GetString(payload, ChunkPayloadKeys.DocumentName),
            ChunkIndex: (int)GetLong(payload, ChunkPayloadKeys.ChunkIndex),
            CharStart: (int)GetLong(payload, ChunkPayloadKeys.CharStart),
            CharEnd: (int)GetLong(payload, ChunkPayloadKeys.CharEnd),
            TenantId: GetString(payload, ChunkPayloadKeys.TenantId),
            AllowedRoles: GetStringList(payload, ChunkPayloadKeys.AllowedRoles),
            AllowedUserIds: GetStringList(payload, ChunkPayloadKeys.AllowedUserIds));
    }

    private static string GetString(IReadOnlyDictionary<string, Value> payload, string key) =>
        payload.TryGetValue(key, out var value) && value.KindCase == Value.KindOneofCase.StringValue
            ? value.StringValue
            : string.Empty;

    private static long GetLong(IReadOnlyDictionary<string, Value> payload, string key)
    {
        if (!payload.TryGetValue(key, out var value))
        {
            return 0;
        }

        return value.KindCase switch
        {
            Value.KindOneofCase.IntegerValue => value.IntegerValue,
            Value.KindOneofCase.DoubleValue => (long)value.DoubleValue,
            _ => 0
        };
    }

    private static IReadOnlyList<string> GetStringList(IReadOnlyDictionary<string, Value> payload, string key)
    {
        if (!payload.TryGetValue(key, out var value))
        {
            return [];
        }

        if (value.KindCase == Value.KindOneofCase.ListValue)
        {
            return value.ListValue.Values
                .Where(v => v.KindCase == Value.KindOneofCase.StringValue)
                .Select(v => v.StringValue)
                .ToList();
        }

        if (value.KindCase == Value.KindOneofCase.StringValue)
        {
            return [value.StringValue];
        }

        return [];
    }

    private static Distance ParseDistance(string distance) =>
        distance.ToLowerInvariant() switch
        {
            "cosine" => Distance.Cosine,
            "euclid" or "euclidean" => Distance.Euclid,
            "dot" => Distance.Dot,
            "manhattan" => Distance.Manhattan,
            _ => Distance.Cosine
        };
}
