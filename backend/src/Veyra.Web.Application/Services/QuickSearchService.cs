using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class QuickSearchService
{
    public const int MinQueryLength = 1;
    public const int MaxQueryLength = 64;

    private readonly IShardRepository _shardRepo;

    public QuickSearchService(IShardRepository shardRepo)
    {
        _shardRepo = shardRepo;
    }

    public static string NormalizeQuery(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var trimmed = raw.Trim();
        return trimmed.Length > MaxQueryLength ? trimmed[..MaxQueryLength] : trimmed;
    }

    public async Task<QuickSearchResponse> SearchAsync(string? rawQuery, CancellationToken ct = default)
    {
        var q = NormalizeQuery(rawQuery);
        if (q.Length < MinQueryLength)
            return new QuickSearchResponse(string.Empty, [], [], []);

        return await _shardRepo.QuickSearchAsync(q, ct);
    }
}
