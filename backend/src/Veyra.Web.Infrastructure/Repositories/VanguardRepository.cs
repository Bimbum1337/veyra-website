using Dapper;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;
using Veyra.Web.Domain.Silkroad;

namespace Veyra.Web.Infrastructure.Repositories;

public sealed class VanguardRepository : IVanguardRepository
{
    private readonly ISqlConnectionFactory _db;
    private readonly ISroLocalizationProvider _loc;
    private readonly short _shardId;

    public VanguardRepository(ISqlConnectionFactory db, ISroLocalizationProvider loc, IOptions<VeyraOptions> options)
    {
        _db = db;
        _loc = loc;
        _shardId = options.Value.ShardId;
    }

    // Settings
    public async Task<IReadOnlyDictionary<string, string>> GetSettingsAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT SettingKey, SettingValue FROM Web.Setting WITH (NOLOCK) WHERE ShardId = @ShardId";
        using var conn = _db.CreateVanguardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct));
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            string key = (string)(r.SettingKey ?? string.Empty);
            if (!string.IsNullOrEmpty(key))
                dict[key] = (string)(r.SettingValue ?? string.Empty);
        }
        return dict;
    }

    public async Task UpsertSettingAsync(string key, string value, CancellationToken ct = default)
    {
        const string sql = """
            IF EXISTS (SELECT 1 FROM Web.Setting WHERE ShardId = @ShardId AND SettingKey = @Key)
                UPDATE Web.Setting SET SettingValue = @Value, UpdatedAtUtc = SYSUTCDATETIME()
                WHERE ShardId = @ShardId AND SettingKey = @Key;
            ELSE
                INSERT INTO Web.Setting (ShardId, SettingKey, SettingValue, UpdatedAtUtc)
                VALUES (@ShardId, @Key, @Value, SYSUTCDATETIME());
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { ShardId = _shardId, Key = key, Value = value }, cancellationToken: ct));
    }

    // Ranking Tabs
    public async Task<IReadOnlyList<RankingTab>> GetRankingTabsAsync(bool enabledOnly = true, CancellationToken ct = default)
    {
        var sql = enabledOnly
            ? "SELECT TabId, Code, Title, IconKey, SortOrder, IsEnabled FROM Web.RankingTab WITH (NOLOCK) WHERE ShardId = @ShardId AND IsEnabled = 1 ORDER BY SortOrder"
            : "SELECT TabId, Code, Title, IconKey, SortOrder, IsEnabled FROM Web.RankingTab WITH (NOLOCK) WHERE ShardId = @ShardId ORDER BY SortOrder";
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<RankingTab>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct))).ToList();
    }

    public async Task<int> UpsertRankingTabAsync(RankingTabUpsertRequest req, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        if (req.TabId is > 0)
        {
            const string updateSql = """
                UPDATE Web.RankingTab
                SET Code = @Code, Title = @Title, IconKey = @IconKey, SortOrder = @SortOrder, IsEnabled = @IsEnabled
                WHERE ShardId = @ShardId AND TabId = @TabId
                """;
            await conn.ExecuteAsync(new CommandDefinition(updateSql, new
            {
                ShardId = _shardId, req.TabId, req.Code, req.Title, req.IconKey, req.SortOrder, req.IsEnabled
            }, cancellationToken: ct));
            return req.TabId.Value;
        }

        const string insertSql = """
            INSERT INTO Web.RankingTab (ShardId, Code, Title, IconKey, SortOrder, IsEnabled)
            OUTPUT INSERTED.TabId
            VALUES (@ShardId, @Code, @Title, @IconKey, @SortOrder, @IsEnabled)
            """;
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(insertSql, new
        {
            ShardId = _shardId, req.Code, req.Title, req.IconKey, req.SortOrder, req.IsEnabled
        }, cancellationToken: ct));
    }

    public async Task DeleteRankingTabAsync(int tabId, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM Web.RankingTab WHERE ShardId = @ShardId AND TabId = @TabId",
            new { ShardId = _shardId, TabId = tabId }, cancellationToken: ct));
    }

    // News
    public async Task<PagedResult<NewsArticle>> GetNewsAsync(string? category, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var offset = (page - 1) * pageSize;

        var whereCat = string.IsNullOrWhiteSpace(category) || category.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : "AND Category = @Category";

        var sql = $"""
            SELECT COUNT(1) FROM Web.News WITH (NOLOCK) WHERE ShardId = @ShardId {whereCat};

            SELECT NewsId, Title, Summary, Content, Category, ImageUrl, PublishedAtUtc, ChangedAtUtc
            FROM Web.News WITH (NOLOCK)
            WHERE ShardId = @ShardId {whereCat}
            ORDER BY PublishedAtUtc DESC, NewsId DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, Category = category?.Trim(), Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));
        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<NewsArticle>()).ToList();
        return new PagedResult<NewsArticle>(items, total, page, pageSize);
    }

    public async Task<NewsArticle?> GetNewsByIdAsync(int newsId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT NewsId, Title, Summary, Content, Category, ImageUrl, PublishedAtUtc, ChangedAtUtc
            FROM Web.News WITH (NOLOCK)
            WHERE ShardId = @ShardId AND NewsId = @NewsId
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<NewsArticle>(
            new CommandDefinition(sql, new { ShardId = _shardId, NewsId = newsId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<string>> GetNewsCategoriesAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT DISTINCT Category FROM Web.News WITH (NOLOCK) WHERE ShardId = @ShardId ORDER BY Category";
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<string>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct))).ToList();
    }

    public async Task<int> UpsertNewsAsync(NewsUpsertRequest req, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        if (req.NewsId is > 0)
        {
            const string updateSql = """
                UPDATE Web.News
                SET Title = @Title, Summary = @Summary, Content = @Content, Category = @Category,
                    ImageUrl = @ImageUrl, PublishedAtUtc = ISNULL(@PublishedAtUtc, PublishedAtUtc),
                    ChangedAtUtc = SYSUTCDATETIME()
                WHERE ShardId = @ShardId AND NewsId = @NewsId
                """;
            await conn.ExecuteAsync(new CommandDefinition(updateSql, new
            {
                ShardId = _shardId, req.NewsId, req.Title, req.Summary, req.Content, req.Category, req.ImageUrl, req.PublishedAtUtc
            }, cancellationToken: ct));
            return req.NewsId.Value;
        }

        const string insertSql = """
            DECLARE @NextId INT = ISNULL((SELECT MAX(NewsId) FROM Web.News WHERE ShardId = @ShardId), 0) + 1;
            INSERT INTO Web.News (ShardId, NewsId, Title, Summary, Content, Category, ImageUrl, PublishedAtUtc, ChangedAtUtc, ChangedByOperatorId)
            VALUES (@ShardId, @NextId, @Title, @Summary, @Content, @Category, @ImageUrl, ISNULL(@PublishedAtUtc, SYSUTCDATETIME()), SYSUTCDATETIME(), 0);
            SELECT @NextId;
            """;
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(insertSql, new
        {
            ShardId = _shardId, req.Title, req.Summary, req.Content, req.Category, req.ImageUrl, req.PublishedAtUtc
        }, cancellationToken: ct));
    }

    public async Task DeleteNewsAsync(int newsId, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM Web.News WHERE ShardId = @ShardId AND NewsId = @NewsId",
            new { ShardId = _shardId, NewsId = newsId }, cancellationToken: ct));
    }

    // Downloads (Note: Description is nvarchar(50), Tags is nvarchar(50))
    public async Task<IReadOnlyList<DownloadMirror>> GetDownloadsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT LinkId, Title, Url, Tags, SizeBytes, Description, ImageUrl, CreatedAtUtc, ChangedAtUtc
            FROM Web.DownloadLink WITH (NOLOCK)
            WHERE ShardId = @ShardId
            ORDER BY LinkId
            """;
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<DownloadMirror>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct))).ToList();
    }

    public async Task<int> UpsertDownloadAsync(DownloadUpsertRequest req, CancellationToken ct = default)
    {
        var desc = req.Description is { Length: > 50 } ? req.Description[..50] : req.Description;
        var tags = req.Tags is { Length: > 50 } ? req.Tags[..50] : req.Tags;

        using var conn = _db.CreateVanguardConnection();
        if (req.LinkId is > 0)
        {
            const string updateSql = """
                UPDATE Web.DownloadLink
                SET Title = @Title, Url = @Url, Tags = @Tags, SizeBytes = @SizeBytes,
                    Description = @Description, ImageUrl = @ImageUrl, ChangedAtUtc = SYSUTCDATETIME()
                WHERE ShardId = @ShardId AND LinkId = @LinkId
                """;
            await conn.ExecuteAsync(new CommandDefinition(updateSql, new
            {
                ShardId = _shardId, req.LinkId, req.Title, req.Url, Tags = tags, req.SizeBytes, Description = desc, req.ImageUrl
            }, cancellationToken: ct));
            return req.LinkId.Value;
        }

        const string insertSql = """
            DECLARE @NextId INT = ISNULL((SELECT MAX(LinkId) FROM Web.DownloadLink WHERE ShardId = @ShardId), 0) + 1;
            INSERT INTO Web.DownloadLink (ShardId, LinkId, Title, Url, Tags, SizeBytes, Description, ImageUrl, CreatedAtUtc, ChangedAtUtc, ChangedByOperatorId)
            VALUES (@ShardId, @NextId, @Title, @Url, @Tags, @SizeBytes, @Description, @ImageUrl, SYSUTCDATETIME(), SYSUTCDATETIME(), 0);
            SELECT @NextId;
            """;
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(insertSql, new
        {
            ShardId = _shardId, req.Title, req.Url, Tags = tags, req.SizeBytes, Description = desc, req.ImageUrl
        }, cancellationToken: ct));
    }

    public async Task DeleteDownloadAsync(int linkId, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM Web.DownloadLink WHERE ShardId = @ShardId AND LinkId = @LinkId",
            new { ShardId = _shardId, LinkId = linkId }, cancellationToken: ct));
    }

    // Pages
    public async Task<IReadOnlyList<CmsPage>> GetPagesAsync(bool activeOnly = true, CancellationToken ct = default)
    {
        var sql = activeOnly
            ? "SELECT PageId, Slug, Title, Content, IsActive, CreatedAtUtc, ChangedAtUtc FROM Web.Page WITH (NOLOCK) WHERE ShardId = @ShardId AND IsActive = 1 ORDER BY Title"
            : "SELECT PageId, Slug, Title, Content, IsActive, CreatedAtUtc, ChangedAtUtc FROM Web.Page WITH (NOLOCK) WHERE ShardId = @ShardId ORDER BY Title";
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<CmsPage>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct))).ToList();
    }

    public async Task<CmsPage?> GetPageBySlugAsync(string slug, CancellationToken ct = default)
    {
        const string sql = """
            SELECT PageId, Slug, Title, Content, IsActive, CreatedAtUtc, ChangedAtUtc
            FROM Web.Page WITH (NOLOCK)
            WHERE ShardId = @ShardId AND Slug = @Slug AND IsActive = 1
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<CmsPage>(
            new CommandDefinition(sql, new { ShardId = _shardId, Slug = slug.Trim() }, cancellationToken: ct));
    }

    public async Task<int> UpsertPageAsync(CmsPageUpsertRequest req, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        if (req.PageId is > 0)
        {
            const string updateSql = """
                UPDATE Web.Page
                SET Slug = @Slug, Title = @Title, Content = @Content, IsActive = @IsActive, ChangedAtUtc = SYSUTCDATETIME()
                WHERE ShardId = @ShardId AND PageId = @PageId
                """;
            await conn.ExecuteAsync(new CommandDefinition(updateSql, new
            {
                ShardId = _shardId, req.PageId, req.Slug, req.Title, req.Content, req.IsActive
            }, cancellationToken: ct));
            return req.PageId.Value;
        }

        const string insertSql = """
            DECLARE @NextId INT = ISNULL((SELECT MAX(PageId) FROM Web.Page WHERE ShardId = @ShardId), 0) + 1;
            INSERT INTO Web.Page (ShardId, PageId, Slug, Title, Content, IsActive, CreatedAtUtc, ChangedAtUtc, ChangedByOperatorId)
            VALUES (@ShardId, @NextId, @Slug, @Title, @Content, @IsActive, SYSUTCDATETIME(), SYSUTCDATETIME(), 0);
            SELECT @NextId;
            """;
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(insertSql, new
        {
            ShardId = _shardId, req.Slug, req.Title, req.Content, req.IsActive
        }, cancellationToken: ct));
    }

    public async Task DeletePageAsync(int pageId, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM Web.Page WHERE ShardId = @ShardId AND PageId = @PageId",
            new { ShardId = _shardId, PageId = pageId }, cancellationToken: ct));
    }

    // Streams
    public async Task<IReadOnlyList<StreamerInfo>> GetStreamsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT StreamId, Platform, Channel, DisplayName, AvatarUrl, CreatedAtUtc, ChangedAtUtc
            FROM Web.Stream WITH (NOLOCK)
            WHERE ShardId = @ShardId
            ORDER BY StreamId
            """;
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<StreamerInfo>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct))).ToList();
    }

    public async Task<int> UpsertStreamAsync(StreamUpsertRequest req, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        if (req.StreamId is > 0)
        {
            const string updateSql = """
                UPDATE Web.Stream
                SET Platform = @Platform, Channel = @Channel, DisplayName = @DisplayName,
                    AvatarUrl = @AvatarUrl, ChangedAtUtc = SYSUTCDATETIME()
                WHERE ShardId = @ShardId AND StreamId = @StreamId
                """;
            await conn.ExecuteAsync(new CommandDefinition(updateSql, new
            {
                ShardId = _shardId, req.StreamId, req.Platform, req.Channel, req.DisplayName, req.AvatarUrl
            }, cancellationToken: ct));
            return req.StreamId.Value;
        }

        const string insertSql = """
            DECLARE @NextId INT = ISNULL((SELECT MAX(StreamId) FROM Web.Stream WHERE ShardId = @ShardId), 0) + 1;
            INSERT INTO Web.Stream (ShardId, StreamId, Platform, Channel, DisplayName, AvatarUrl, CreatedAtUtc, ChangedAtUtc, ChangedByOperatorId)
            VALUES (@ShardId, @NextId, @Platform, @Channel, @DisplayName, @AvatarUrl, SYSUTCDATETIME(), SYSUTCDATETIME(), 0);
            SELECT @NextId;
            """;
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(insertSql, new
        {
            ShardId = _shardId, req.Platform, req.Channel, req.DisplayName, req.AvatarUrl
        }, cancellationToken: ct));
    }

    public async Task DeleteStreamAsync(int streamId, CancellationToken ct = default)
    {
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM Web.Stream WHERE ShardId = @ShardId AND StreamId = @StreamId",
            new { ShardId = _shardId, StreamId = streamId }, cancellationToken: ct));
    }

    // Schedules (Event.Definition + Config.Schedule)
    public async Task<IReadOnlyList<RawVanguardScheduleRow>> GetSchedulesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT s.ScheduleId, s.FeatureCode, s.Name, s.Cron, s.TimeZone, s.DurationSeconds, s.IsEnabled,
                   d.Description AS EventDescription
            FROM Config.Schedule s WITH (NOLOCK)
            LEFT JOIN Event.Definition d WITH (NOLOCK)
                ON d.ShardId = s.ShardId AND d.FeatureCode = s.FeatureCode
            WHERE s.ShardId = @ShardId AND s.IsEnabled = 1
            """;
        using var conn = _db.CreateVanguardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct));
        var list = new List<RawVanguardScheduleRow>();
        foreach (var r in rows)
        {
            int scheduleId = Convert.ToInt32(r.ScheduleId ?? 0);
            string featureCode = (string)(r.FeatureCode ?? string.Empty);
            string name = (string)(r.Name ?? string.Empty);
            string cron = (string)(r.Cron ?? string.Empty);
            string tz = (string)(r.TimeZone ?? "UTC");
            int dur = Convert.ToInt32(r.DurationSeconds ?? 0);
            bool enabled = r.IsEnabled is bool b ? b : Convert.ToInt32(r.IsEnabled ?? 0) != 0;
            string? desc = r.EventDescription as string;
            list.Add(new RawVanguardScheduleRow(scheduleId, featureCode, name, cron, tz, dur, enabled, desc));
        }
        return list;
    }

    // Logs (KillLog, RareDropLog, GlobalChatLog)
    public async Task<PagedResult<KillLogEntry>> GetKillLogsAsync(byte killKind, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        var searchFilter = string.IsNullOrWhiteSpace(search)
            ? string.Empty
            : "AND (kc.CharName16 LIKE @Search OR vc.CharName16 LIKE @Search OR ro.CodeName128 LIKE @Search)";

        var sql = $"""
            SELECT COUNT(1)
            FROM Log.KillLog k WITH (NOLOCK)
            LEFT JOIN SILKROAD_R_SHARD.dbo._Char kc WITH (NOLOCK) ON kc.CharID = k.KillerCharId
            LEFT JOIN SILKROAD_R_SHARD.dbo._Char vc WITH (NOLOCK) ON vc.CharID = k.KilledCharId
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon ro WITH (NOLOCK) ON ro.ID = k.RefObjId
            WHERE k.ShardId = @ShardId AND k.KillKind = @KillKind {searchFilter};

            SELECT k.KillId, k.AtUtc, k.KillKind,
                   k.KillerCharId, ISNULL(kc.CharName16, '') AS KillerName,
                   k.KilledCharId, vc.CharName16 AS KilledName,
                   k.RefObjId, ro.NameStrID128 AS TargetNameStr, ro.CodeName128 AS TargetCodeName,
                   k.WorldId, k.RegionId
            FROM Log.KillLog k WITH (NOLOCK)
            LEFT JOIN SILKROAD_R_SHARD.dbo._Char kc WITH (NOLOCK) ON kc.CharID = k.KillerCharId
            LEFT JOIN SILKROAD_R_SHARD.dbo._Char vc WITH (NOLOCK) ON vc.CharID = k.KilledCharId
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon ro WITH (NOLOCK) ON ro.ID = k.RefObjId
            WHERE k.ShardId = @ShardId AND k.KillKind = @KillKind {searchFilter}
            ORDER BY k.AtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, KillKind = killKind, Search = $"%{search?.Trim()}%", Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var rows = await multi.ReadAsync<dynamic>();
        var items = rows.Select(r => new KillLogEntry(
            (long)r.KillId,
            (DateTime)r.AtUtc,
            (byte)r.KillKind,
            (int)r.KillerCharId,
            (string)(r.KillerName ?? string.Empty),
            (int?)r.KilledCharId,
            (string?)r.KilledName,
            (int?)r.RefObjId,
            r.TargetNameStr is string sn ? _loc.Resolve(sn, (string?)r.TargetCodeName) : (string?)r.KilledName,
            (short)r.WorldId,
            (short)r.RegionId)).ToList();

        return new PagedResult<KillLogEntry>(items, total, page, pageSize);
    }

    public async Task<PagedResult<SoxDropEntry>> GetSoxDropsAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        var searchFilter = string.IsNullOrWhiteSpace(search)
            ? string.Empty
            : "AND (d.CharName LIKE @Search OR ri.CodeName128 LIKE @Search OR rm.CodeName128 LIKE @Search)";

        var sql = $"""
            SELECT COUNT(1)
            FROM Log.RareDropLog d WITH (NOLOCK)
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon ri WITH (NOLOCK) ON ri.ID = d.RefItemId
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon rm WITH (NOLOCK) ON rm.ID = d.MonsterRefObjId
            WHERE d.ShardId = @ShardId {searchFilter};

            SELECT d.DropId, d.AtUtc, d.CharId, d.CharName, d.RefItemId,
                   ri.CodeName128 AS ItemCode, ri.NameStrID128 AS ItemNameStr, ri.AssocFileIcon128 AS ItemIcon,
                   ISNULL(roi.ItemClass, 0) AS ItemClass,
                   d.MonsterRefObjId, rm.CodeName128 AS MobCode, rm.NameStrID128 AS MobNameStr,
                   d.RegionId
            FROM Log.RareDropLog d WITH (NOLOCK)
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon ri WITH (NOLOCK) ON ri.ID = d.RefItemId
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjItem roi WITH (NOLOCK) ON roi.ID = ri.Link
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon rm WITH (NOLOCK) ON rm.ID = d.MonsterRefObjId
            WHERE d.ShardId = @ShardId {searchFilter}
            ORDER BY d.AtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, Search = $"%{search?.Trim()}%", Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var rows = await multi.ReadAsync<dynamic>();
        var items = rows.Select(r =>
        {
            var code = (string)(r.ItemCode ?? string.Empty);
            var cls = (int)(r.ItemClass ?? 0);
            return new SoxDropEntry(
                (long)r.DropId,
                (DateTime)r.AtUtc,
                (int)r.CharId,
                (string)(r.CharName ?? string.Empty),
                (int)r.RefItemId,
                _loc.Resolve((string?)r.ItemNameStr, code),
                code,
                SroIconMapper.NormalizeItemIcon((string?)r.ItemIcon),
                SroReferenceData.GetSoxType(code, cls),
                (int)r.MonsterRefObjId,
                _loc.Resolve((string?)r.MobNameStr, (string?)r.MobCode),
                (short)r.RegionId);
        }).ToList();

        return new PagedResult<SoxDropEntry>(items, total, page, pageSize);
    }

    public async Task<PagedResult<GlobalChatEntry>> GetGlobalChatsAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        var searchFilter = string.IsNullOrWhiteSpace(search)
            ? string.Empty
            : "AND (CharName LIKE @Search OR Message LIKE @Search)";

        var sql = $"""
            SELECT COUNT(1) FROM Log.GlobalChatLog WITH (NOLOCK) WHERE ShardId = @ShardId {searchFilter};

            SELECT MessageId, AtUtc, CharId, CharName, Message
            FROM Log.GlobalChatLog WITH (NOLOCK)
            WHERE ShardId = @ShardId {searchFilter}
            ORDER BY AtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, Search = $"%{search?.Trim()}%", Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<GlobalChatEntry>()).ToList();
        return new PagedResult<GlobalChatEntry>(items, total, page, pageSize);
    }

    // Vote
    public async Task<IReadOnlyList<VoteSiteStatus>> GetVoteSitesForUserAsync(int? userJid, CancellationToken ct = default)
    {
        const string sql = """
            SELECT s.SiteCode, s.Name, s.VoteUrl, s.PostbackParameter, s.RewardSilk, s.CooldownHours, s.IsEnabled,
                   lv.NextVoteAtUtc
            FROM Web.VoteSite s WITH (NOLOCK)
            OUTER APPLY (
                SELECT TOP 1 NextVoteAtUtc
                FROM Web.VoteLog v WITH (NOLOCK)
                WHERE v.ShardId = s.ShardId AND v.SiteCode = s.SiteCode AND v.UserJid = @UserJid
                ORDER BY v.VotedAtUtc DESC
            ) lv
            WHERE s.ShardId = @ShardId AND s.IsEnabled = 1
            ORDER BY s.Name
            """;
        using var conn = _db.CreateVanguardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new { ShardId = _shardId, UserJid = userJid ?? -1 }, cancellationToken: ct));
        var now = DateTime.UtcNow;
        return rows.Select(r =>
        {
            DateTime? nextAt = r.NextVoteAtUtc is DateTime dt ? dt : null;
            var canVote = !nextAt.HasValue || nextAt.Value <= now;
            return new VoteSiteStatus(
                (string)r.SiteCode, (string)r.Name, (string)r.VoteUrl, (string)r.PostbackParameter,
                (int)r.RewardSilk, (int)r.CooldownHours, (bool)r.IsEnabled, canVote, nextAt);
        }).ToList();
    }

    public async Task<VoteSiteRow?> GetVoteSiteByCodeAsync(string siteCode, CancellationToken ct = default)
    {
        const string sql = """
            SELECT SiteCode, Name, VoteUrl, PostbackParameter, RewardSilk, CooldownHours, IsEnabled
            FROM Web.VoteSite WITH (NOLOCK)
            WHERE ShardId = @ShardId AND SiteCode = @SiteCode
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<VoteSiteRow>(
            new CommandDefinition(sql, new { ShardId = _shardId, SiteCode = siteCode }, cancellationToken: ct));
    }

    public async Task<bool> IsVotePostbackSourceAllowedAsync(string siteCode, string ipAddress, CancellationToken ct = default)
    {
        const string sql = """
            SELECT COUNT(1) FROM Web.VoteSiteSource WITH (NOLOCK)
            WHERE ShardId = @ShardId AND SiteCode = @SiteCode AND SourceAddress = @SourceAddress
            """;
        using var conn = _db.CreateVanguardConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { ShardId = _shardId, SiteCode = siteCode, SourceAddress = ipAddress }, cancellationToken: ct));
        return count > 0;
    }

    public async Task<DateTime?> GetLastVoteNextAtAsync(int userJid, string siteCode, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP 1 NextVoteAtUtc FROM Web.VoteLog WITH (NOLOCK)
            WHERE ShardId = @ShardId AND UserJid = @UserJid AND SiteCode = @SiteCode
            ORDER BY VotedAtUtc DESC
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<DateTime?>(
            new CommandDefinition(sql, new { ShardId = _shardId, UserJid = userJid, SiteCode = siteCode }, cancellationToken: ct));
    }

    public async Task RecordVoteAsync(int userJid, string siteCode, byte[] addressHash, int cooldownHours, Guid? transferId, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Web.VoteLog (ShardId, UserJid, SiteCode, AddressHash, VotedAtUtc, NextVoteAtUtc, TransferId)
            VALUES (@ShardId, @UserJid, @SiteCode, @AddressHash, SYSUTCDATETIME(), DATEADD(HOUR, @CooldownHours, SYSUTCDATETIME()), @TransferId)
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, UserJid = userJid, SiteCode = siteCode, AddressHash = addressHash, CooldownHours = cooldownHours, TransferId = transferId
        }, cancellationToken: ct));
    }

    // Donations
    public async Task<IReadOnlyList<DonateProvider>> GetDonateProvidersAsync(bool enabledOnly = true, CancellationToken ct = default)
    {
        var sql = enabledOnly
            ? "SELECT ProviderCode, DisplayName, IsEnabled, SortOrder, ConfigJson, PackagesJson, UpdatedAtUtc FROM Web.DonateProvider WITH (NOLOCK) WHERE ShardId = @ShardId AND IsEnabled = 1 ORDER BY SortOrder"
            : "SELECT ProviderCode, DisplayName, IsEnabled, SortOrder, ConfigJson, PackagesJson, UpdatedAtUtc FROM Web.DonateProvider WITH (NOLOCK) WHERE ShardId = @ShardId ORDER BY SortOrder";
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<DonateProvider>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct))).ToList();
    }

    public async Task<DonateProvider?> GetDonateProviderByCodeAsync(string providerCode, CancellationToken ct = default)
    {
        const string sql = """
            SELECT ProviderCode, DisplayName, IsEnabled, SortOrder, ConfigJson, PackagesJson, UpdatedAtUtc
            FROM Web.DonateProvider WITH (NOLOCK)
            WHERE ShardId = @ShardId AND ProviderCode = @ProviderCode
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<DonateProvider>(
            new CommandDefinition(sql, new { ShardId = _shardId, ProviderCode = providerCode }, cancellationToken: ct));
    }

    public async Task UpsertDonateProviderAsync(DonateProviderUpsertRequest req, CancellationToken ct = default)
    {
        const string sql = """
            IF EXISTS (SELECT 1 FROM Web.DonateProvider WHERE ShardId = @ShardId AND ProviderCode = @ProviderCode)
                UPDATE Web.DonateProvider
                SET DisplayName = @DisplayName, IsEnabled = @IsEnabled, SortOrder = @SortOrder,
                    ConfigJson = @ConfigJson, PackagesJson = @PackagesJson, UpdatedAtUtc = SYSUTCDATETIME()
                WHERE ShardId = @ShardId AND ProviderCode = @ProviderCode;
            ELSE
                INSERT INTO Web.DonateProvider (ShardId, ProviderCode, DisplayName, IsEnabled, SortOrder, ConfigJson, PackagesJson, UpdatedAtUtc)
                VALUES (@ShardId, @ProviderCode, @DisplayName, @IsEnabled, @SortOrder, @ConfigJson, @PackagesJson, SYSUTCDATETIME());
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, req.ProviderCode, req.DisplayName, req.IsEnabled, req.SortOrder, req.ConfigJson, req.PackagesJson
        }, cancellationToken: ct));
    }

    public async Task CreateDonateOrderAsync(DonateOrder order, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Web.DonateOrder
                (OrderId, ShardId, UserJid, ProviderCode, ExternalId, PackageId, AmountUsd, SilkAmount, BonusSilk, Status, CreatedAtUtc, CompletedAtUtc)
            VALUES
                (@OrderId, @ShardId, @UserJid, @ProviderCode, @ExternalId, @PackageId, @AmountUsd, @SilkAmount, @BonusSilk, @Status, @CreatedAtUtc, @CompletedAtUtc)
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            order.OrderId, ShardId = _shardId, order.UserJid, order.ProviderCode, order.ExternalId, order.PackageId,
            order.AmountUsd, order.SilkAmount, order.BonusSilk, order.Status, order.CreatedAtUtc, order.CompletedAtUtc
        }, cancellationToken: ct));
    }

    public async Task<DonateOrder?> GetDonateOrderByIdAsync(Guid orderId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT OrderId, UserJid, ProviderCode, ExternalId, PackageId, AmountUsd, SilkAmount, BonusSilk, Status, CreatedAtUtc, CompletedAtUtc
            FROM Web.DonateOrder WITH (NOLOCK)
            WHERE ShardId = @ShardId AND OrderId = @OrderId
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<DonateOrder>(
            new CommandDefinition(sql, new { ShardId = _shardId, OrderId = orderId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<DonateOrder>> GetDonateOrdersByUserAsync(int userJid, int limit = 50, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP (@Limit) OrderId, UserJid, ProviderCode, ExternalId, PackageId, AmountUsd, SilkAmount, BonusSilk, Status, CreatedAtUtc, CompletedAtUtc
            FROM Web.DonateOrder WITH (NOLOCK)
            WHERE ShardId = @ShardId AND UserJid = @UserJid
            ORDER BY CreatedAtUtc DESC
            """;
        using var conn = _db.CreateVanguardConnection();
        return (await conn.QueryAsync<DonateOrder>(
            new CommandDefinition(sql, new { ShardId = _shardId, UserJid = userJid, Limit = Math.Clamp(limit, 1, 200) }, cancellationToken: ct))).ToList();
    }

    public async Task<PagedResult<DonateOrder>> GetAllDonateOrdersAsync(string? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;
        var filter = string.IsNullOrWhiteSpace(status) || status.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : "AND Status = @Status";

        var sql = $"""
            SELECT COUNT(1) FROM Web.DonateOrder WITH (NOLOCK) WHERE ShardId = @ShardId {filter};

            SELECT OrderId, UserJid, ProviderCode, ExternalId, PackageId, AmountUsd, SilkAmount, BonusSilk, Status, CreatedAtUtc, CompletedAtUtc
            FROM Web.DonateOrder WITH (NOLOCK)
            WHERE ShardId = @ShardId {filter}
            ORDER BY CreatedAtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, Status = status?.Trim(), Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<DonateOrder>()).ToList();
        return new PagedResult<DonateOrder>(items, total, page, pageSize);
    }

    public async Task<bool> TryCompleteDonateOrderAsync(Guid orderId, string? externalId, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Web.DonateOrder
            SET Status = 'Completed',
                ExternalId = COALESCE(@ExternalId, ExternalId),
                CompletedAtUtc = SYSUTCDATETIME()
            WHERE ShardId = @ShardId AND OrderId = @OrderId AND Status = 'Pending'
            """;
        using var conn = _db.CreateVanguardConnection();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { ShardId = _shardId, OrderId = orderId, ExternalId = externalId }, cancellationToken: ct));
        return affected == 1;
    }

    public async Task UpdateDonateOrderStatusAsync(Guid orderId, string status, string? externalId, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Web.DonateOrder
            SET Status = @Status, ExternalId = COALESCE(@ExternalId, ExternalId)
            WHERE ShardId = @ShardId AND OrderId = @OrderId
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { ShardId = _shardId, OrderId = orderId, Status = status, ExternalId = externalId }, cancellationToken: ct));
    }

    // Economy.Ledger
    public async Task RecordEconomyLedgerAsync(
        int userJid, int? charId, byte currencyKind, long delta, long? balanceBefore, long? balanceAfter,
        short reasonCode, string featureCode, long refId, string? performedBy, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Economy.Ledger
                (ShardId, AtUtc, CurrencyKind, UserJid, CharId, Delta, BalanceBefore, BalanceAfter,
                 ReasonCode, FeatureCode, RefKind, RefId, TransferId, State, PerformedBy, AppliedAtUtc)
            VALUES
                (@ShardId, SYSUTCDATETIME(), @CurrencyKind, @UserJid, @CharId, @Delta, @BalanceBefore, @BalanceAfter,
                 @ReasonCode, @FeatureCode, 1, @RefId, NEWID(), 2, @PerformedBy, SYSUTCDATETIME())
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, CurrencyKind = currencyKind, UserJid = userJid, CharId = charId,
            Delta = delta, BalanceBefore = balanceBefore, BalanceAfter = balanceAfter,
            ReasonCode = reasonCode, FeatureCode = featureCode, RefId = refId, PerformedBy = performedBy
        }, cancellationToken: ct));
    }

    // Reseller
    public async Task RecordResellerTransferAsync(int resellerJid, int targetJid, string targetCharName, int silkAmount, string? note, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Web.ResellerLog (ShardId, ResellerJid, TargetJid, TargetCharName, SilkAmount, Note, CreatedAtUtc)
            VALUES (@ShardId, @ResellerJid, @TargetJid, @TargetCharName, @SilkAmount, @Note, SYSUTCDATETIME())
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, ResellerJid = resellerJid, TargetJid = targetJid,
            TargetCharName = targetCharName, SilkAmount = silkAmount, Note = note
        }, cancellationToken: ct));
    }

    public async Task<PagedResult<ResellerTransferLog>> GetResellerLogsAsync(int? resellerJid, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;
        var filter = resellerJid.HasValue ? "AND r.ResellerJid = @ResellerJid" : string.Empty;

        var sql = $"""
            SELECT COUNT(1) FROM Web.ResellerLog r WITH (NOLOCK) WHERE r.ShardId = @ShardId {filter};

            SELECT r.LogId, r.ResellerJid, u.StrUserID AS ResellerUsername,
                   r.TargetJid, r.TargetCharName, r.SilkAmount, r.Note, r.CreatedAtUtc
            FROM Web.ResellerLog r WITH (NOLOCK)
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.TB_User u WITH (NOLOCK) ON u.JID = r.ResellerJid
            WHERE r.ShardId = @ShardId {filter}
            ORDER BY r.CreatedAtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, ResellerJid = resellerJid, Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<ResellerTransferLog>()).ToList();
        return new PagedResult<ResellerTransferLog>(items, total, page, pageSize);
    }

    // Account tokens (Email verification = 1, Password reset = 2)
    public async Task StoreAccountTokenAsync(int userJid, byte tokenKind, byte[] tokenHash, TimeSpan lifetime, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Web.AccountToken (ShardId, TokenHash, TokenKind, UserJid, CreatedAtUtc, ExpiresAtUtc, ConsumedAtUtc)
            VALUES (@ShardId, @TokenHash, @TokenKind, @UserJid, SYSUTCDATETIME(), DATEADD(SECOND, @Seconds, SYSUTCDATETIME()), NULL)
            """;
        using var conn = _db.CreateVanguardConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, TokenHash = tokenHash, TokenKind = tokenKind, UserJid = userJid, Seconds = (int)lifetime.TotalSeconds
        }, cancellationToken: ct));
    }

    public async Task<int?> ConsumeAccountTokenAsync(byte tokenKind, byte[] tokenHash, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Web.AccountToken
            SET ConsumedAtUtc = SYSUTCDATETIME()
            OUTPUT INSERTED.UserJid
            WHERE ShardId = @ShardId
              AND TokenKind = @TokenKind
              AND TokenHash = @TokenHash
              AND ConsumedAtUtc IS NULL
              AND ExpiresAtUtc > SYSUTCDATETIME()
            """;
        using var conn = _db.CreateVanguardConnection();
        return await conn.QueryFirstOrDefaultAsync<int?>(
            new CommandDefinition(sql, new { ShardId = _shardId, TokenKind = tokenKind, TokenHash = tokenHash }, cancellationToken: ct));
    }

    // Financial stats
    public async Task<FinancialStatsRow> GetFinancialStatsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                ISNULL(SUM(CASE WHEN Status = 'Completed' THEN AmountUsd ELSE 0 END), 0) AS TotalRevenueUsd,
                ISNULL(SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END), 0) AS CompletedOrders,
                ISNULL(SUM(CASE WHEN Status = 'Pending' THEN 1 ELSE 0 END), 0) AS PendingOrders,
                ISNULL(SUM(CASE WHEN Status = 'Completed' THEN CAST(SilkAmount AS BIGINT) ELSE 0 END), 0) AS TotalSilkSold,
                ISNULL(SUM(CASE WHEN Status = 'Completed' THEN CAST(BonusSilk AS BIGINT) ELSE 0 END), 0) AS TotalBonusSilk
            FROM Web.DonateOrder WITH (NOLOCK)
            WHERE ShardId = @ShardId;

            SELECT ISNULL(SUM(CAST(SilkAmount AS BIGINT)), 0) FROM Web.ResellerLog WITH (NOLOCK) WHERE ShardId = @ShardId;
            SELECT COUNT(1) FROM Web.VoteLog WITH (NOLOCK) WHERE ShardId = @ShardId;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct));
        var d = await multi.ReadSingleAsync<dynamic>();
        var resellerSilk = await multi.ReadSingleAsync<long>();
        var totalVotes = await multi.ReadSingleAsync<int>();

        return new FinancialStatsRow(
            TotalRevenueUsd: (decimal)d.TotalRevenueUsd,
            CompletedOrders: (int)d.CompletedOrders,
            PendingOrders: (int)d.PendingOrders,
            TotalSilkSold: (long)d.TotalSilkSold,
            TotalBonusSilk: (long)d.TotalBonusSilk,
            TotalResellerSilk: resellerSilk,
            TotalVotes: totalVotes);
    }

    // Phase 2: Unique Board (World.UniqueHudEntry or iconic default list + KillLog + Rank.KillCount)
    public async Task<UniqueBoardResponse> GetUniqueBoardAsync(CancellationToken ct = default)
    {
        const string sql = """
            DECLARE @HasHud BIT = CASE WHEN EXISTS (
                SELECT 1 FROM World.UniqueHudEntry WITH (NOLOCK) WHERE ShardId = @ShardId AND IsEnabled = 1
            ) THEN 1 ELSE 0 END;

            ;WITH TargetUniques AS (
                SELECT rc.ID AS RefObjId,
                       rc.CodeName128 AS CodeName,
                       rc.NameStrID128 AS NameStrId,
                       ISNULL(CAST(roc.Lvl AS INT), 0) AS Level,
                       u.DisplayOrder
                FROM World.UniqueHudEntry u WITH (NOLOCK)
                INNER JOIN SILKROAD_R_SHARD.dbo._RefObjCommon rc WITH (NOLOCK) ON rc.ID = u.RefObjId
                LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjChar roc WITH (NOLOCK) ON roc.ID = rc.Link
                WHERE @HasHud = 1 AND u.ShardId = @ShardId AND u.IsEnabled = 1

                UNION ALL

                SELECT rc.ID AS RefObjId,
                       rc.CodeName128 AS CodeName,
                       rc.NameStrID128 AS NameStrId,
                       ISNULL(CAST(roc.Lvl AS INT), 0) AS Level,
                       100 + ROW_NUMBER() OVER (ORDER BY rc.ReqLevel1 ASC, rc.ID ASC) AS DisplayOrder
                FROM SILKROAD_R_SHARD.dbo._RefObjCommon rc WITH (NOLOCK)
                LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjChar roc WITH (NOLOCK) ON roc.ID = rc.Link
                WHERE @HasHud = 0 AND rc.CodeName128 IN (
                    'MOB_CH_TIGERWOMAN', 'MOB_EU_KERBEROS', 'MOB_AM_IVY', 'MOB_OA_URUCHI',
                    'MOB_KK_ISYUTARU', 'MOB_TK_BONELORD', 'MOB_RM_TAHOMET', 'MOB_TQ_WHITESNAKE',
                    'MOB_RM_ROC', 'MOB_ARABIA_MUSTAFA', 'MOB_ARABIA_KARKADANN', 'MOB_ARABIA_KHULOOD',
                    'MOB_SD_SELKIS', 'MOB_SD_NEITH', 'MOB_SD_ANUBIS',
                    'MOB_SD_ISIS', 'MOB_SD_HAROERIS', 'MOB_SD_SETH'
                )
            )
            SELECT tu.RefObjId, tu.CodeName, tu.NameStrId, tu.Level,
                   lk.KillerName AS LastKiller,
                   lk.AtUtc AS LastKillAtUtc,
                   ISNULL(tk.TotalKills, 0) AS TotalKills
            FROM TargetUniques tu
            OUTER APPLY (
                SELECT TOP 1 kc.CharName16 AS KillerName, k.AtUtc
                FROM Log.KillLog k WITH (NOLOCK)
                LEFT JOIN SILKROAD_R_SHARD.dbo._Char kc WITH (NOLOCK) ON kc.CharID = k.KillerCharId
                WHERE k.ShardId = @ShardId AND k.KillKind = 3 AND k.RefObjId = tu.RefObjId
                ORDER BY k.AtUtc DESC
            ) lk
            OUTER APPLY (
                SELECT SUM(CAST(c.KillCount AS BIGINT)) AS TotalKills
                FROM Rank.KillCount c WITH (NOLOCK)
                WHERE c.ShardId = @ShardId AND c.KillKind = 3 AND c.RefObjId = tu.RefObjId
            ) tk
            ORDER BY tu.DisplayOrder ASC, tu.Level ASC;

            SELECT TOP 10
                   c.CharId,
                   ISNULL(ch.CharName16, '') AS CharName,
                   SUM(CAST(c.KillCount AS BIGINT)) AS Kills,
                   MAX(c.LastKillAtUtc) AS LastKillAtUtc
            FROM Rank.KillCount c WITH (NOLOCK)
            INNER JOIN SILKROAD_R_SHARD.dbo._Char ch WITH (NOLOCK) ON ch.CharID = c.CharId AND ch.Deleted = 0
            WHERE c.ShardId = @ShardId AND c.KillKind = 3
            GROUP BY c.CharId, ch.CharName16
            ORDER BY SUM(CAST(c.KillCount AS BIGINT)) DESC, MAX(c.LastKillAtUtc) DESC;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(
            new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct));

        var uniquesRaw = await multi.ReadAsync<dynamic>();
        var huntersRaw = await multi.ReadAsync<dynamic>();

        var uniques = uniquesRaw.Select(r =>
        {
            var codeName = (string)(r.CodeName ?? string.Empty);
            return new UniqueBoardEntry(
                RefObjId: (int)r.RefObjId,
                CodeName: codeName,
                Name: _loc.Resolve((string?)r.NameStrId, codeName),
                Level: Convert.ToInt32(r.Level ?? 0),
                PortraitUrl: SroIconMapper.GetUniquePortraitUrl(codeName),
                LastKiller: (string?)r.LastKiller,
                LastKillAtUtc: r.LastKillAtUtc is DateTime dt ? (DateTime?)dt : null,
                TotalKills: Convert.ToInt64(r.TotalKills ?? 0));
        }).ToList();

        var hunters = new List<UniqueHunterRank>();
        int rank = 0;
        foreach (var h in huntersRaw)
        {
            rank++;
            hunters.Add(new UniqueHunterRank(
                Rank: rank,
                CharId: (int)h.CharId,
                CharName: (string)(h.CharName ?? string.Empty),
                Kills: Convert.ToInt64(h.Kills ?? 0),
                LastKillAtUtc: h.LastKillAtUtc is DateTime dt ? (DateTime?)dt : null));
        }

        return new UniqueBoardResponse(uniques, hunters);
    }

    // Phase 2: Alchemy Rates (NOTE: [Rule] MUST be bracketed — reserved T-SQL keyword!)
    public async Task<(IReadOnlyList<RawAlchemyElixirRateRow> ElixirRates, IReadOnlyList<RawAlchemyPowderRateRow> PowderRates)> GetRawAlchemyRatesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT ElixirCodeName, Plus, SuccessRate
            FROM [Rule].AlchemyElixirRate WITH (NOLOCK)
            WHERE ShardId = @ShardId
            ORDER BY Plus ASC, ElixirCodeName ASC;

            SELECT PowderCodeName, Plus, SuccessRate
            FROM [Rule].AlchemyPowderRate WITH (NOLOCK)
            WHERE ShardId = @ShardId
            ORDER BY Plus ASC, PowderCodeName ASC;
            """;

        using var conn = _db.CreateVanguardConnection();
        using var multi = await conn.QueryMultipleAsync(
            new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct));

        var elixirs = (await multi.ReadAsync<RawAlchemyElixirRateRow>()).ToList();
        var powders = (await multi.ReadAsync<RawAlchemyPowderRateRow>()).ToList();
        return (elixirs, powders);
    }
}
