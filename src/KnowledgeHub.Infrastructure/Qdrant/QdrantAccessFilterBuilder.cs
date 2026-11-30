using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Domain.Documents;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;

namespace KnowledgeHub.Infrastructure.Qdrant;

public static class QdrantAccessFilterBuilder
{
    public static Filter? Build(VectorSearchFilter? filter)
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
}
