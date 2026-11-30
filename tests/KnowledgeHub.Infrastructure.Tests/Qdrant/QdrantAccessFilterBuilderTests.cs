using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Domain.Documents;
using KnowledgeHub.Infrastructure.Qdrant;
using Qdrant.Client.Grpc;

namespace KnowledgeHub.Infrastructure.Tests.Qdrant;

public sealed class QdrantAccessFilterBuilderTests
{
    [Fact]
    public void Build_NullFilter_ReturnsNull()
    {
        Assert.Null(QdrantAccessFilterBuilder.Build(null));
    }

    [Fact]
    public void Build_TenantOnly_RequiresTenantAndPublicAccessBranch()
    {
        var filter = QdrantAccessFilterBuilder.Build(new VectorSearchFilter("acme"));

        Assert.NotNull(filter);
        Assert.Equal(2, filter.Must.Count);
        Assert.Contains(filter.Must, c => IsKeywordMatch(c, ChunkPayloadKeys.TenantId, "acme"));

        var access = GetNestedFilter(filter.Must[1]);
        Assert.NotNull(access);
        Assert.Equal(1u, access.MinShould.MinCount);
        Assert.Single(access.Should); // public IsEmpty branch only
    }

    [Fact]
    public void Build_WithUserId_AddsAllowedUserIdsMatch()
    {
        var filter = QdrantAccessFilterBuilder.Build(
            new VectorSearchFilter("acme", UserId: "u1"));

        Assert.NotNull(filter);
        var access = GetNestedFilter(filter.Must[1]);
        Assert.NotNull(access);
        Assert.Equal(2, access.Should.Count);
        Assert.Contains(access.Should, c => IsKeywordMatch(c, ChunkPayloadKeys.AllowedUserIds, "u1"));
    }

    [Fact]
    public void Build_WithRoles_AddsMatchPerRole()
    {
        var filter = QdrantAccessFilterBuilder.Build(
            new VectorSearchFilter("acme", Roles: ["viewer", "editor"]));

        Assert.NotNull(filter);
        var access = GetNestedFilter(filter.Must[1]);
        Assert.NotNull(access);
        Assert.Equal(3, access.Should.Count); // public + 2 roles
        Assert.Contains(access.Should, c => IsKeywordMatch(c, ChunkPayloadKeys.AllowedRoles, "viewer"));
        Assert.Contains(access.Should, c => IsKeywordMatch(c, ChunkPayloadKeys.AllowedRoles, "editor"));
    }

    [Fact]
    public void Build_WithoutUserOrRoles_StillHasPublicBranchAndMinShould()
    {
        var filter = QdrantAccessFilterBuilder.Build(new VectorSearchFilter("tenant-x"));

        Assert.NotNull(filter);
        var access = GetNestedFilter(filter.Must[1]);
        Assert.NotNull(access);
        Assert.Equal(1u, access.MinShould.MinCount);
        Assert.Single(access.Should);
        Assert.Equal(Condition.ConditionOneOfOneofCase.Filter, access.Should[0].ConditionOneOfCase);
    }

    private static Filter? GetNestedFilter(Condition condition) =>
        condition.ConditionOneOfCase == Condition.ConditionOneOfOneofCase.Filter
            ? condition.Filter
            : null;

    private static bool IsKeywordMatch(Condition condition, string key, string value)
    {
        if (condition.ConditionOneOfCase != Condition.ConditionOneOfOneofCase.Field)
        {
            return false;
        }

        var field = condition.Field;
        return field.Key == key
            && field.Match.MatchValueCase == Match.MatchValueOneofCase.Keyword
            && field.Match.Keyword == value;
    }
}
