using MongoDB.Bson;

namespace ProcureManagement.Models;

public sealed class PagedProcurementOrders
{
    public required IReadOnlyList<BsonDocument> Items { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public required long TotalCount { get; init; }

    public long TotalPages => TotalCount / PageSize + (TotalCount % PageSize == 0 ? 0 : 1);
}
