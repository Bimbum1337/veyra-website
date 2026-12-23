using System.Data;
using Dapper;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Silkroad;
using Veyra.Web.Domain.Enums;
using Veyra.Web.Domain.Models;
using Veyra.Web.Domain.Silkroad;

namespace Veyra.Web.Infrastructure.Repositories;

public sealed class ShardRepository : IShardRepository
{
    private readonly ISqlConnectionFactory _db;
    private readonly ISroLocalizationProvider _loc;
    private readonly short _shardId;

    private sealed class MasteryRow
    {
        public int MasteryID { get; set; }
        public byte Level { get; set; }
    }

    private const string ItemSelectCols = """
        CAST(inv.Slot AS INT) AS Slot, i.ID64 AS ItemId64, i.RefItemID AS RefItemId,
        ISNULL(i.OptLevel, CAST(0 AS TINYINT)) AS OptLevel, ISNULL(i.Variance, 0) AS Variance, ISNULL(i.Data, 0) AS Data,
        ISNULL(bo.nOptValue, 0) AS Advance,
        ISNULL(i.MagParam1, 0) AS MagParam1, ISNULL(i.MagParam2, 0) AS MagParam2,
        ISNULL(i.MagParam3, 0) AS MagParam3, ISNULL(i.MagParam4, 0) AS MagParam4,
        ISNULL(i.MagParam5, 0) AS MagParam5, ISNULL(i.MagParam6, 0) AS MagParam6,
        ISNULL(i.MagParam7, 0) AS MagParam7, ISNULL(i.MagParam8, 0) AS MagParam8,
        ISNULL(i.MagParam9, 0) AS MagParam9, ISNULL(i.MagParam10, 0) AS MagParam10,
        ISNULL(i.MagParam11, 0) AS MagParam11, ISNULL(i.MagParam12, 0) AS MagParam12,
        ISNULL(rc.CodeName128, '') AS CodeName128, ISNULL(rc.NameStrID128, '') AS NameStrID128, ISNULL(rc.AssocFileIcon128, '') AS AssocFileIcon128,
        CAST(rc.TypeID1 AS INT) AS TypeID1, CAST(rc.TypeID2 AS INT) AS TypeID2, CAST(rc.TypeID3 AS INT) AS TypeID3, CAST(rc.TypeID4 AS INT) AS TypeID4,
        CAST(rc.Country AS INT) AS Country, CAST(rc.Rarity AS INT) AS Rarity, CAST(rc.ReqLevel1 AS INT) AS ReqLevel1, ISNULL(rc.ReqLevelType2, -1) AS ReqLevelType2, CAST(rc.ReqLevel2 AS INT) AS ReqLevel2,
        ISNULL(ri.MaxStack, 1) AS MaxStack, CAST(ISNULL(ri.ReqGender, 0) AS INT) AS ReqGender, CAST(ISNULL(ri.ItemClass, 0) AS INT) AS ItemClass,
        ISNULL(CAST(ri.Dur_L AS REAL), 0) AS Dur_L, ISNULL(CAST(ri.Dur_U AS REAL), 0) AS Dur_U,
        ISNULL(CAST(ri.PD_L AS REAL), 0) AS PD_L, ISNULL(CAST(ri.PD_U AS REAL), 0) AS PD_U, ISNULL(CAST(ri.PDInc AS REAL), 0) AS PDInc,
        ISNULL(CAST(ri.ER_L AS REAL), 0) AS ER_L, ISNULL(CAST(ri.ER_U AS REAL), 0) AS ER_U, ISNULL(CAST(ri.ERInc AS REAL), 0) AS ERInc,
        ISNULL(CAST(ri.PAR_L AS REAL), 0) AS PAR_L, ISNULL(CAST(ri.PAR_U AS REAL), 0) AS PAR_U, ISNULL(CAST(ri.PARInc AS REAL), 0) AS PARInc,
        ISNULL(CAST(ri.BR_L AS REAL), 0) AS BR_L, ISNULL(CAST(ri.BR_U AS REAL), 0) AS BR_U,
        ISNULL(CAST(ri.MD_L AS REAL), 0) AS MD_L, ISNULL(CAST(ri.MD_U AS REAL), 0) AS MD_U, ISNULL(CAST(ri.MDInc AS REAL), 0) AS MDInc,
        ISNULL(CAST(ri.MAR_L AS REAL), 0) AS MAR_L, ISNULL(CAST(ri.MAR_U AS REAL), 0) AS MAR_U, ISNULL(CAST(ri.MARInc AS REAL), 0) AS MARInc,
        ISNULL(CAST(ri.PDStr_L AS REAL), 0) AS PDStr_L, ISNULL(CAST(ri.PDStr_U AS REAL), 0) AS PDStr_U,
        ISNULL(CAST(ri.MDInt_L AS REAL), 0) AS MDInt_L, ISNULL(CAST(ri.MDInt_U AS REAL), 0) AS MDInt_U,
        ISNULL(CAST(ri.PAttackMin_L AS REAL), 0) AS PAttackMin_L, ISNULL(CAST(ri.PAttackMin_U AS REAL), 0) AS PAttackMin_U,
        ISNULL(CAST(ri.PAttackMax_L AS REAL), 0) AS PAttackMax_L, ISNULL(CAST(ri.PAttackMax_U AS REAL), 0) AS PAttackMax_U,
        ISNULL(CAST(ri.PAttackInc AS REAL), 0) AS PAttackInc,
        ISNULL(CAST(ri.MAttackMin_L AS REAL), 0) AS MAttackMin_L, ISNULL(CAST(ri.MAttackMin_U AS REAL), 0) AS MAttackMin_U,
        ISNULL(CAST(ri.MAttackMax_L AS REAL), 0) AS MAttackMax_L, ISNULL(CAST(ri.MAttackMax_U AS REAL), 0) AS MAttackMax_U,
        ISNULL(CAST(ri.MAttackInc AS REAL), 0) AS MAttackInc,
        ISNULL(CAST(ri.PAStrMin_L AS REAL), 0) AS PAStrMin_L, ISNULL(CAST(ri.PAStrMin_U AS REAL), 0) AS PAStrMin_U,
        ISNULL(CAST(ri.PAStrMax_L AS REAL), 0) AS PAStrMax_L, ISNULL(CAST(ri.PAStrMax_U AS REAL), 0) AS PAStrMax_U,
        ISNULL(CAST(ri.MAInt_Min_L AS REAL), 0) AS MAInt_Min_L, ISNULL(CAST(ri.MAInt_Min_U AS REAL), 0) AS MAInt_Min_U,
        ISNULL(CAST(ri.MAInt_Max_L AS REAL), 0) AS MAInt_Max_L, ISNULL(CAST(ri.MAInt_Max_U AS REAL), 0) AS MAInt_Max_U,
        ISNULL(CAST(ri.HR_L AS REAL), 0) AS HR_L, ISNULL(CAST(ri.HR_U AS REAL), 0) AS HR_U, ISNULL(CAST(ri.HRInc AS REAL), 0) AS HRInc,
        ISNULL(CAST(ri.CHR_L AS REAL), 0) AS CHR_L, ISNULL(CAST(ri.CHR_U AS REAL), 0) AS CHR_U
        """;

    public ShardRepository(ISqlConnectionFactory db, ISroLocalizationProvider loc, IOptions<VeyraOptions> options)
    {
        _db = db;
        _loc = loc;
        _shardId = options.Value.ShardId;
    }

    public async Task<int> GetOnlinePlayerCountAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT ISNULL((
                SELECT TOP 1 CAST(nUserCount AS INT)
                FROM SILKROAD_R_ACCOUNT.dbo._ShardCurrentUser WITH (NOLOCK)
                WHERE nShardID = @ShardId
                ORDER BY nID DESC
            ), 0)
            """;
        using var conn = _db.CreateAccountConnection();
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { ShardId = _shardId }, cancellationToken: ct));
    }

    private const string NonGmCharFilter = """
        AND c.CharID > 0
        AND NOT EXISTS (
            SELECT 1
            FROM _User gm_u WITH (NOLOCK)
            INNER JOIN SILKROAD_R_ACCOUNT.dbo.TB_User gm_acc WITH (NOLOCK) ON gm_acc.JID = gm_u.UserJID
            WHERE gm_u.CharID = c.CharID
              AND (gm_acc.sec_primary <> 3 OR gm_acc.sec_content <> 3)
        )
        """;

    private const string NonGmGuildFilter = """
        AND NOT EXISTS (
            SELECT 1
            FROM _GuildMember gm_m WITH (NOLOCK)
            INNER JOIN _User gm_u WITH (NOLOCK) ON gm_u.CharID = gm_m.CharID
            INNER JOIN SILKROAD_R_ACCOUNT.dbo.TB_User gm_acc WITH (NOLOCK) ON gm_acc.JID = gm_u.UserJID
            WHERE gm_m.GuildID = g.ID
              AND gm_m.MemberClass = 0
              AND (gm_acc.sec_primary <> 3 OR gm_acc.sec_content <> 3)
        )
        """;

    private const string NonGmUnionLeadFilter = """
        AND NOT EXISTS (
            SELECT 1
            FROM _GuildMember gm_m WITH (NOLOCK)
            INNER JOIN _User gm_u WITH (NOLOCK) ON gm_u.CharID = gm_m.CharID
            INNER JOIN SILKROAD_R_ACCOUNT.dbo.TB_User gm_acc WITH (NOLOCK) ON gm_acc.JID = gm_u.UserJID
            WHERE gm_m.GuildID = ac.Ally1
              AND gm_m.MemberClass = 0
              AND (gm_acc.sec_primary <> 3 OR gm_acc.sec_content <> 3)
        )
        """;

    private const string NonGmBoardSnapshotCharFilter = """
        AND NOT EXISTS (
            SELECT 1
            FROM _Char gm_c WITH (NOLOCK)
            INNER JOIN _User gm_u WITH (NOLOCK) ON gm_u.CharID = gm_c.CharID
            INNER JOIN SILKROAD_R_ACCOUNT.dbo.TB_User gm_acc WITH (NOLOCK) ON gm_acc.JID = gm_u.UserJID
            WHERE gm_c.CharName16 = bs.CharName COLLATE DATABASE_DEFAULT
              AND (gm_acc.sec_primary <> 3 OR gm_acc.sec_content <> 3)
        )
        """;

    public async Task<int> GetTotalCharacterCountAsync(CancellationToken ct = default)
    {
        using var conn = _db.CreateShardConnection();
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM _Char c WITH (NOLOCK) WHERE c.Deleted = 0 {NonGmCharFilter}", cancellationToken: ct));
    }

    public async Task<int> GetTotalGuildCountAsync(CancellationToken ct = default)
    {
        using var conn = _db.CreateShardConnection();
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM _Guild g WITH (NOLOCK) WHERE g.ID > 0 {NonGmGuildFilter}", cancellationToken: ct));
    }

    public async Task<PagedResult<RankingEntry>> GetRankingsAsync(RankingKind kind, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;
        var hasSearch = !string.IsNullOrWhiteSpace(search);
        var searchPattern = hasSearch ? $"%{search!.Trim()}%" : null;

        var sql = kind switch
        {
            RankingKind.Level => BuildLevelRankingSql(hasSearch),
            RankingKind.ItemPoints => BuildItemPointsRankingSql(hasSearch),
            RankingKind.Guild => BuildGuildRankingSql(hasSearch),
            RankingKind.Union => BuildUnionRankingSql(hasSearch),
            RankingKind.Honor => BuildHonorRankingSql(hasSearch),
            RankingKind.Job => BuildJobRankingSql(1, hasSearch),
            RankingKind.JobHunter => BuildJobRankingSql(3, hasSearch),
            RankingKind.JobThief => BuildJobRankingSql(2, hasSearch),
            RankingKind.Unique => BuildKillCountRankingSql(3, hasSearch),
            RankingKind.Pvp => BuildKillCountRankingSql(1, hasSearch),
            RankingKind.JobKills => BuildKillCountRankingSql(2, hasSearch),
            RankingKind.Survival => BuildSurvivalRankingSql(hasSearch),
            _ => BuildLevelRankingSql(hasSearch)
        };

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            ShardId = _shardId, Search = searchPattern, Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var rows = await multi.ReadAsync<dynamic>();

        var entries = new List<RankingEntry>(pageSize);
        int idx = 0;
        foreach (var r in rows)
        {
            idx++;
            var crestBytes = r.CrestBinary is byte[] b ? b : null;
            int refObjId = r.RefObjId is int ro ? ro : 0;
            int jobType = r.JobType is int jt ? jt : (r.JobType is byte jtb ? jtb : 0);

            entries.Add(new RankingEntry(
                Rank: offset + idx,
                EntityId: (int)r.EntityId,
                Name: (string)(r.Name ?? string.Empty),
                SecondaryName: (string?)r.SecondaryName,
                Race: refObjId > 0 ? SroIconMapper.GetRaceCode(refObjId) : null,
                RaceIcon: refObjId > 0 ? SroIconMapper.GetRaceIcon(refObjId) : null,
                AvatarIcon: refObjId > 0 ? SroIconMapper.GetCharacterAvatarIcon(refObjId) : null,
                JobIcon: jobType > 0 ? SroIconMapper.GetJobIcon(jobType) : null,
                GuildCrestBase64: crestBytes is not null ? GuildCrestDecoder.DecodeToBase64Png(crestBytes) : null,
                Level: r.Level is int lv ? lv : (r.Level is byte lvb ? lvb : 0),
                Score: r.Score is long sc ? sc : Convert.ToInt64(r.Score ?? 0),
                SecondaryScore: r.SecondaryScore is long ssc ? ssc : Convert.ToInt64(r.SecondaryScore ?? 0),
                Extra: (string?)r.Extra,
                IsOnline: r.IsOnline is int ol ? ol == 1 : (r.IsOnline is bool ob && ob)));
        }

        return new PagedResult<RankingEntry>(entries, total, page, pageSize);
    }

    private static string BuildLevelRankingSql(bool hasSearch)
    {
        var filter = hasSearch ? "AND c.CharName16 LIKE @Search" : string.Empty;
        return $"""
            SELECT COUNT(1) FROM _Char c WITH (NOLOCK) WHERE c.Deleted = 0 {NonGmCharFilter} {filter};

            SELECT c.CharID AS EntityId, c.CharName16 AS Name, g.Name AS SecondaryName,
                   c.RefObjID AS RefObjId, ISNULL(tj.JobType, 0) AS JobType, gc.CrestBinary,
                   CAST(c.CurLevel AS INT) AS Level,
                   CAST(c.CurLevel AS BIGINT) AS Score,
                   CAST(c.ExpOffset AS BIGINT) AS SecondaryScore,
                   NULL AS Extra,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            WHERE c.Deleted = 0 {NonGmCharFilter} {filter}
            ORDER BY c.CurLevel DESC, c.ExpOffset DESC, c.CharID ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildItemPointsRankingSql(bool hasSearch)
    {
        var filter = hasSearch ? "AND c.CharName16 LIKE @Search" : string.Empty;
        // Set-based SQL approximation matching gear degree + plus + rare bonuses (zero N+1!)
        return $"""
            SELECT COUNT(1) FROM _Char c WITH (NOLOCK) WHERE c.Deleted = 0 {NonGmCharFilter} {filter};

            WITH GearScores AS (
                SELECT inv.CharID,
                       SUM(
                           (CEILING(CAST(ri.ItemClass AS FLOAT) / 3.0) * 10)
                           + ((CAST(i.OptLevel AS INT) + ISNULL(bo.nOptValue, 0)) * 14)
                           + (CASE
                                WHEN rc.CodeName128 LIKE '%LEGEND%' THEN 125
                                WHEN rc.CodeName128 LIKE '%C_RARE%' THEN 100
                                WHEN rc.CodeName128 LIKE '%SET_B_RARE%' THEN 100
                                WHEN rc.CodeName128 LIKE '%SET_A_RARE%' THEN 75
                                WHEN rc.CodeName128 LIKE '%B_RARE%' THEN 50
                                WHEN rc.CodeName128 LIKE '%A_RARE%' THEN 25
                                ELSE 0
                              END)
                       ) AS GearPoints
                FROM _Inventory inv WITH (NOLOCK)
                INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
                INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
                INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
                LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
                WHERE inv.Slot BETWEEN 0 AND 12
                GROUP BY inv.CharID
            )
            SELECT c.CharID AS EntityId, c.CharName16 AS Name, g.Name AS SecondaryName,
                   c.RefObjID AS RefObjId, ISNULL(tj.JobType, 0) AS JobType, gc.CrestBinary,
                   CAST(c.CurLevel AS INT) AS Level,
                   CAST(ISNULL(gs.GearPoints, 0) AS BIGINT) AS Score,
                   CAST(c.CurLevel AS BIGINT) AS SecondaryScore,
                   NULL AS Extra,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN GearScores gs ON gs.CharID = c.CharID
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            WHERE c.Deleted = 0 {NonGmCharFilter} {filter}
            ORDER BY ISNULL(gs.GearPoints, 0) DESC, c.CurLevel DESC, c.ExpOffset DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildGuildRankingSql(bool hasSearch)
    {
        var filter = hasSearch ? "AND g.Name LIKE @Search" : string.Empty;
        return $"""
            SELECT COUNT(1) FROM _Guild g WITH (NOLOCK) WHERE g.ID > 0 {NonGmGuildFilter} {filter};

            SELECT g.ID AS EntityId, g.Name AS Name,
                   gm_lead.CharName AS SecondaryName,
                   0 AS RefObjId, 0 AS JobType, gc.CrestBinary,
                   CAST(g.Lvl AS INT) AS Level,
                   CAST(g.GatheredSP AS BIGINT) AS Score,
                   CAST(ISNULL(mc.MemberCount, 0) AS BIGINT) AS SecondaryScore,
                   CASE WHEN sf.FortressID IS NOT NULL THEN CAST(sf.FortressID AS NVARCHAR(16)) ELSE NULL END AS Extra,
                   0 AS IsOnline
            FROM _Guild g WITH (NOLOCK)
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN (
                SELECT GuildID, COUNT(1) AS MemberCount FROM _GuildMember WITH (NOLOCK) GROUP BY GuildID
            ) mc ON mc.GuildID = g.ID
            OUTER APPLY (
                SELECT TOP 1 CharName FROM _GuildMember gm WITH (NOLOCK)
                WHERE gm.GuildID = g.ID ORDER BY gm.MemberClass ASC
            ) gm_lead
            LEFT JOIN _SiegeFortress sf WITH (NOLOCK) ON sf.GuildID = g.ID AND sf.GuildID > 0
            WHERE g.ID > 0 {NonGmGuildFilter} {filter}
            ORDER BY g.Lvl DESC, g.GatheredSP DESC, ISNULL(mc.MemberCount, 0) DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildUnionRankingSql(bool hasSearch)
    {
        var filter = hasSearch ? "AND lead.Name LIKE @Search" : string.Empty;
        return $"""
            SELECT COUNT(1)
            FROM _AlliedClans ac WITH (NOLOCK)
            LEFT JOIN _Guild lead WITH (NOLOCK) ON lead.ID = ac.Ally1
            WHERE ac.ID > 0 {NonGmUnionLeadFilter} {filter};

            SELECT ac.ID AS EntityId,
                   ISNULL(lead.Name, CONCAT('Union #', ac.ID)) AS Name,
                   CAST((CASE WHEN ac.Ally1 > 0 THEN 1 ELSE 0 END + CASE WHEN ac.Ally2 > 0 THEN 1 ELSE 0 END +
                         CASE WHEN ac.Ally3 > 0 THEN 1 ELSE 0 END + CASE WHEN ac.Ally4 > 0 THEN 1 ELSE 0 END) AS NVARCHAR(16)) AS SecondaryName,
                   0 AS RefObjId, 0 AS JobType, gc.CrestBinary,
                   ISNULL(CAST(lead.Lvl AS INT), 1) AS Level,
                   CAST(ISNULL(sp.TotalSp, 0) AS BIGINT) AS Score,
                   CAST(ISNULL(sp.TotalMembers, 0) AS BIGINT) AS SecondaryScore,
                   NULL AS Extra,
                   0 AS IsOnline
            FROM _AlliedClans ac WITH (NOLOCK)
            LEFT JOIN _Guild lead WITH (NOLOCK) ON lead.ID = ac.Ally1
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = ac.Ally1
            OUTER APPLY (
                SELECT SUM(CAST(g.GatheredSP AS BIGINT)) AS TotalSp,
                       (SELECT COUNT(1) FROM _GuildMember gm WITH (NOLOCK) WHERE gm.GuildID IN (ac.Ally1, ac.Ally2, ac.Ally3, ac.Ally4) AND gm.GuildID > 0) AS TotalMembers
                FROM _Guild g WITH (NOLOCK)
                WHERE g.ID IN (ac.Ally1, ac.Ally2, ac.Ally3, ac.Ally4) AND g.ID > 0
            ) sp
            WHERE ac.ID > 0 {NonGmUnionLeadFilter} {filter}
            ORDER BY ISNULL(sp.TotalSp, 0) DESC, ac.ID ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildHonorRankingSql(bool hasSearch)
    {
        var filter = hasSearch ? "AND c.CharName16 LIKE @Search" : string.Empty;
        return $"""
            SELECT COUNT(1)
            FROM _TrainingCampMember tcm WITH (NOLOCK)
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = tcm.CharID AND c.Deleted = 0
            WHERE tcm.MemberClass = 0 {NonGmCharFilter} {filter};

            SELECT c.CharID AS EntityId, c.CharName16 AS Name, g.Name AS SecondaryName,
                   c.RefObjID AS RefObjId, ISNULL(tj.JobType, 0) AS JobType, gc.CrestBinary,
                   CAST(c.CurLevel AS INT) AS Level,
                   CAST(tcm.HonorPoint AS BIGINT) AS Score,
                   CAST(ISNULL(tc.GraduateCount, 0) AS BIGINT) AS SecondaryScore,
                   CAST(ISNULL(hr.Ranking, 0) AS NVARCHAR(16)) AS Extra,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _TrainingCampMember tcm WITH (NOLOCK)
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = tcm.CharID AND c.Deleted = 0
            LEFT JOIN _TrainingCamp tc WITH (NOLOCK) ON tc.ID = tcm.CampID
            LEFT JOIN _TrainingCampHonorRank hr WITH (NOLOCK) ON hr.CampID = tcm.CampID
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            WHERE tcm.MemberClass = 0 {NonGmCharFilter} {filter}
            ORDER BY tcm.HonorPoint DESC, ISNULL(tc.GraduateCount, 0) DESC, c.CharID ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildJobRankingSql(int jobTypeFilter, bool hasSearch)
    {
        var filter = hasSearch ? "AND c.CharName16 LIKE @Search" : string.Empty;
        return $"""
            SELECT COUNT(1)
            FROM _CharTrijob tj WITH (NOLOCK)
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = tj.CharID AND c.Deleted = 0
            WHERE tj.JobType = {jobTypeFilter} {NonGmCharFilter} {filter};

            SELECT c.CharID AS EntityId, c.CharName16 AS Name, c.NickName16 AS SecondaryName,
                   c.RefObjID AS RefObjId, CAST(tj.JobType AS INT) AS JobType, gc.CrestBinary,
                   CAST(tj.Level AS INT) AS Level,
                   CAST(tj.Exp AS BIGINT) AS Score,
                   CAST(tj.Contribution AS BIGINT) AS SecondaryScore,
                   g.Name AS Extra,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _CharTrijob tj WITH (NOLOCK)
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = tj.CharID AND c.Deleted = 0
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            WHERE tj.JobType = {jobTypeFilter} {NonGmCharFilter} {filter}
            ORDER BY tj.Level DESC, tj.Exp DESC, tj.Contribution DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildKillCountRankingSql(byte killKind, bool hasSearch)
    {
        var filter = hasSearch ? "AND c.CharName16 LIKE @Search" : string.Empty;
        return $"""
            WITH AggKills AS (
                SELECT CharId, SUM(KillCount) AS TotalKills
                FROM SILKROAD_R_VANGUARD.Rank.KillCount WITH (NOLOCK)
                WHERE ShardId = @ShardId AND KillKind = {killKind}
                GROUP BY CharId
            )
            SELECT COUNT(1)
            FROM AggKills ak
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = ak.CharId AND c.Deleted = 0
            WHERE 1=1 {NonGmCharFilter} {filter};

            WITH AggKills AS (
                SELECT CharId, SUM(KillCount) AS TotalKills
                FROM SILKROAD_R_VANGUARD.Rank.KillCount WITH (NOLOCK)
                WHERE ShardId = @ShardId AND KillKind = {killKind}
                GROUP BY CharId
            )
            SELECT c.CharID AS EntityId, c.CharName16 AS Name, g.Name AS SecondaryName,
                   c.RefObjID AS RefObjId, ISNULL(tj.JobType, 0) AS JobType, gc.CrestBinary,
                   CAST(c.CurLevel AS INT) AS Level,
                   CAST(ak.TotalKills AS BIGINT) AS Score,
                   CAST(c.CurLevel AS BIGINT) AS SecondaryScore,
                   NULL AS Extra,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM AggKills ak
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = ak.CharId AND c.Deleted = 0
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            WHERE 1=1 {NonGmCharFilter} {filter}
            ORDER BY ak.TotalKills DESC, c.CurLevel DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    private static string BuildSurvivalRankingSql(bool hasSearch)
    {
        var filter = hasSearch ? "AND bs.CharName LIKE @Search" : string.Empty;
        return $"""
            SELECT COUNT(1)
            FROM SILKROAD_R_VANGUARD.Rank.BoardSnapshot bs WITH (NOLOCK)
            INNER JOIN SILKROAD_R_VANGUARD.Rank.Board b WITH (NOLOCK)
                ON b.ShardId = bs.ShardId AND b.BoardId = bs.BoardId AND b.Name LIKE '%Survival%'
            WHERE bs.ShardId = @ShardId {NonGmBoardSnapshotCharFilter} {filter};

            SELECT ISNULL(c.CharID, bs.RankNo) AS EntityId, bs.CharName AS Name, g.Name AS SecondaryName,
                   ISNULL(c.RefObjID, 0) AS RefObjId, 0 AS JobType, gc.CrestBinary,
                   ISNULL(CAST(c.CurLevel AS INT), 0) AS Level,
                   CAST(bs.Points AS BIGINT) AS Score,
                   CAST(bs.JobLevel AS BIGINT) AS SecondaryScore,
                   NULL AS Extra,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM SILKROAD_R_VANGUARD.Rank.BoardSnapshot bs WITH (NOLOCK)
            INNER JOIN SILKROAD_R_VANGUARD.Rank.Board b WITH (NOLOCK)
                ON b.ShardId = bs.ShardId AND b.BoardId = bs.BoardId AND b.Name LIKE '%Survival%'
            LEFT JOIN _Char c WITH (NOLOCK) ON c.CharName16 = bs.CharName COLLATE DATABASE_DEFAULT AND c.Deleted = 0
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            WHERE bs.ShardId = @ShardId {NonGmBoardSnapshotCharFilter} {filter}
            ORDER BY bs.RankNo ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
    }

    /// <summary>
    /// Batched QueryMultipleAsync: fetches complete player profile, masteries, equipment, avatars, and job gear in 1 round-trip!
    /// </summary>
    public async Task<CharacterProfile?> GetCharacterProfileAsync(string charName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(charName)) return null;

        const string sql = $"""
            DECLARE @CharId INT = (SELECT TOP 1 CharID FROM _Char WITH (NOLOCK) WHERE CharName16 = @CharName AND Deleted = 0);
            IF @CharId IS NULL RETURN;

            -- Result 1: Core character + guild + job + honor + VIP + kill counts
            SELECT c.CharID, c.CharName16, c.RefObjID, c.CurLevel, c.MaxLevel, c.ExpOffset,
                   c.Strength, c.Intellect, c.HP, c.MP, c.RemainGold, c.RemainSkillPoint,
                   c.DailyPK, c.TotalPK, c.GuildID, c.LatestRegion, c.LastLogout,
                   g.Name AS GuildName, gc.CrestBinary,
                   ISNULL(tj.JobType, 0) AS JobType, ISNULL(tj.Level, 0) AS JobLevel,
                   ISNULL(tcm.HonorPoint, 0) AS HonorPoints, ISNULL(hr.Ranking, 0) AS HonorRank,
                   ISNULL(vip.VIPLv, 0) AS VipLevel,
                   CASE WHEN ou.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline,
                   ISNULL(kc_u.Cnt, 0) AS UniqueKills,
                   ISNULL(kc_p.Cnt, 0) AS PvpKills,
                   ISNULL(kc_j.Cnt, 0) AS JobKills
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            LEFT JOIN _TrainingCampMember tcm WITH (NOLOCK) ON tcm.CharID = c.CharID
            LEFT JOIN _TrainingCampHonorRank hr WITH (NOLOCK) ON hr.CampID = tcm.CampID
            LEFT JOIN _User ou WITH (NOLOCK) ON ou.CharID = c.CharID
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.TB_User acc WITH (NOLOCK) ON acc.JID = ou.UserJID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_VIP_Info vip WITH (NOLOCK) ON vip.JID = acc.PortalJID
            OUTER APPLY (SELECT SUM(KillCount) AS Cnt FROM SILKROAD_R_VANGUARD.Rank.KillCount WITH (NOLOCK) WHERE ShardId = @ShardId AND CharId = c.CharID AND KillKind = 3) kc_u
            OUTER APPLY (SELECT SUM(KillCount) AS Cnt FROM SILKROAD_R_VANGUARD.Rank.KillCount WITH (NOLOCK) WHERE ShardId = @ShardId AND CharId = c.CharID AND KillKind = 1) kc_p
            OUTER APPLY (SELECT SUM(KillCount) AS Cnt FROM SILKROAD_R_VANGUARD.Rank.KillCount WITH (NOLOCK) WHERE ShardId = @ShardId AND CharId = c.CharID AND KillKind = 2) kc_j
            WHERE c.CharID = @CharId;

            -- Result 2: Masteries
            SELECT MasteryID, Level FROM _CharSkillMastery WITH (NOLOCK)
            WHERE CharID = @CharId AND Level > 0
            ORDER BY Level DESC, MasteryID ASC;

            -- Result 3: Equipped items (slots 0..12)
            SELECT {ItemSelectCols}
            FROM _Inventory inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.CharID = @CharId AND inv.Slot BETWEEN 0 AND 12
            ORDER BY inv.Slot;

            -- Result 4: Avatar items
            SELECT {ItemSelectCols}
            FROM _InventoryForAvatar inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.CharID = @CharId
            ORDER BY inv.Slot;

            -- Result 5: Job equipment
            SELECT {ItemSelectCols}
            FROM _TradeEquipInventory inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.CharID = @CharId
            ORDER BY inv.Slot;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new { CharName = charName.Trim(), ShardId = _shardId }, cancellationToken: ct));

        var core = await multi.ReadFirstOrDefaultAsync<dynamic>();
        if (core is null) return null;

        var masteriesRaw = await multi.ReadAsync<MasteryRow>();
        var equipRaw = await multi.ReadAsync<RawItemRow>();
        var avatarRaw = await multi.ReadAsync<RawItemRow>();
        var jobEquipRaw = await multi.ReadAsync<RawItemRow>();

        var masteries = masteriesRaw.Select(m => new CharacterMastery(
            m.MasteryID,
            SroReferenceData.GetMasteryName(m.MasteryID),
            SroIconMapper.NormalizeMasteryIcon(m.MasteryID),
            m.Level)).ToList();

        var equipment = equipRaw.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();
        var avatars = avatarRaw.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();
        var jobEquip = jobEquipRaw.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();

        int refObjId = (int)core.RefObjID;
        int jobType = Convert.ToInt32(core.JobType);
        int honorRank = Convert.ToInt32(core.HonorRank);
        int vipLevel = Convert.ToInt32(core.VipLevel);
        int totalItemPoints = equipment.Sum(e => e.ItemPoints);

        return new CharacterProfile(
            CharId: (int)core.CharID,
            CharName: (string)core.CharName16,
            RefObjId: refObjId,
            Race: SroIconMapper.GetRaceCode(refObjId),
            RaceIcon: SroIconMapper.GetRaceIcon(refObjId),
            AvatarIcon: SroIconMapper.GetCharacterAvatarIcon(refObjId),
            Level: Convert.ToInt32(core.CurLevel),
            MaxLevel: Convert.ToInt32(core.MaxLevel),
            ExpOffset: Convert.ToInt64(core.ExpOffset),
            Strength: Convert.ToInt32(core.Strength),
            Intellect: Convert.ToInt32(core.Intellect),
            Hp: Convert.ToInt32(core.HP),
            Mp: Convert.ToInt32(core.MP),
            RemainGold: Convert.ToInt64(core.RemainGold),
            RemainSkillPoint: Convert.ToInt32(core.RemainSkillPoint),
            DailyPk: Convert.ToInt32(core.DailyPK),
            TotalPk: Convert.ToInt32(core.TotalPK),
            GuildId: Convert.ToInt32(core.GuildID),
            GuildName: (string?)core.GuildName,
            GuildCrestBase64: core.CrestBinary is byte[] cb ? GuildCrestDecoder.DecodeToBase64Png(cb) : null,
            JobType: jobType,
            JobName: SroIconMapper.GetJobName(jobType),
            JobIcon: SroIconMapper.GetJobIcon(jobType),
            JobLevel: Convert.ToInt32(core.JobLevel),
            HonorPoints: Convert.ToInt32(core.HonorPoints),
            HonorRank: honorRank,
            HonorIcon: honorRank > 0 ? SroIconMapper.GetHonorBadgeIcon(honorRank) : string.Empty,
            VipLevel: vipLevel,
            VipIcon: SroIconMapper.GetVipBadgeIcon(vipLevel),
            ItemPoints: totalItemPoints,
            UniqueKills: Convert.ToInt32(core.UniqueKills),
            PvpKills: Convert.ToInt32(core.PvpKills),
            PvpDeaths: 0,
            JobKills: Convert.ToInt32(core.JobKills),
            IsOnline: Convert.ToInt32(core.IsOnline) == 1,
            LatestRegion: Convert.ToInt32(core.LatestRegion),
            LastLogout: core.LastLogout is DateTime dt ? (DateTime?)dt : null,
            Masteries: masteries,
            Equipment: equipment,
            Avatars: avatars,
            JobEquipment: jobEquip);
    }

    public async Task<GuildDetail?> GetGuildDetailAsync(string guildName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(guildName)) return null;

        const string sql = """
            DECLARE @GuildId INT = (SELECT TOP 1 ID FROM _Guild WITH (NOLOCK) WHERE Name = @Name AND ID > 0);
            IF @GuildId IS NULL RETURN;

            SELECT g.ID, g.Name, g.Lvl, g.GatheredSP, g.FoundationDate, g.Alliance,
                   g.MasterCommentTitle, g.MasterComment, g.Gold, gc.CrestBinary, sf.FortressID
            FROM _Guild g WITH (NOLOCK)
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _SiegeFortress sf WITH (NOLOCK) ON sf.GuildID = g.ID AND sf.GuildID > 0
            WHERE g.ID = @GuildId;

            SELECT gm.CharID, gm.CharName, CAST(gm.CharLevel AS INT) AS CharLevel, gm.RefObjID,
                   gm.MemberClass, CAST(gm.GP_Donation AS BIGINT) AS GP_Donation,
                   gm.Contribution, gm.GuildWarKill, gm.GuildWarKilled, gm.JoinDate,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _GuildMember gm WITH (NOLOCK)
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = gm.CharID
            WHERE gm.GuildID = @GuildId
            ORDER BY gm.MemberClass ASC, gm.CharLevel DESC, gm.GP_Donation DESC;

            SELECT g2.ID AS GuildId, g2.Name, CAST(g2.Lvl AS INT) AS Level,
                   (SELECT COUNT(1) FROM _GuildMember gm2 WITH (NOLOCK) WHERE gm2.GuildID = g2.ID) AS MemberCount,
                   CAST(g2.GatheredSP AS BIGINT) AS GatheredSp, gc2.CrestBinary
            FROM _Guild g2 WITH (NOLOCK)
            LEFT JOIN _GuildCrest gc2 WITH (NOLOCK) ON gc2.GuildID = g2.ID
            WHERE g2.Alliance > 0 AND g2.Alliance = (SELECT Alliance FROM _Guild WITH (NOLOCK) WHERE ID = @GuildId) AND g2.ID <> @GuildId;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new { Name = guildName.Trim() }, cancellationToken: ct));

        var g = await multi.ReadFirstOrDefaultAsync<dynamic>();
        if (g is null) return null;

        var membersRaw = await multi.ReadAsync<dynamic>();
        var alliesRaw = await multi.ReadAsync<dynamic>();

        var members = membersRaw.Select(m => new GuildMemberSummary(
            (int)m.CharID, (string)m.CharName, (int)m.CharLevel, (int)m.RefObjID,
            SroIconMapper.GetRaceCode((int)m.RefObjID), Convert.ToInt32(m.MemberClass),
            (long)m.GP_Donation, Convert.ToInt32(m.Contribution), Convert.ToInt32(m.GuildWarKill),
            Convert.ToInt32(m.GuildWarKilled), m.JoinDate is DateTime jd ? (DateTime?)jd : null,
            Convert.ToInt32(m.IsOnline) == 1)).ToList();

        var allies = alliesRaw.Select(a => new UnionMemberGuild(
            (int)a.GuildId, (string)a.Name, (int)a.Level, (int)a.MemberCount, (long)a.GatheredSp,
            a.CrestBinary is byte[] acb ? GuildCrestDecoder.DecodeToBase64Png(acb) : null)).ToList();

        string? fortressName = g.FortressID is int fid && SroReferenceData.FortressNames.TryGetValue(fid, out var fn) ? fn : null;

        return new GuildDetail(
            GuildId: (int)g.ID,
            Name: (string)g.Name,
            Level: Convert.ToInt32(g.Lvl),
            GatheredSp: Convert.ToInt64(g.GatheredSP),
            FoundationDate: g.FoundationDate is DateTime fd ? (DateTime?)fd : null,
            AllianceId: Convert.ToInt32(g.Alliance),
            MasterCommentTitle: (string?)g.MasterCommentTitle,
            MasterComment: (string?)g.MasterComment,
            Gold: Convert.ToInt64(g.Gold),
            CrestBase64: g.CrestBinary is byte[] cb ? GuildCrestDecoder.DecodeToBase64Png(cb) : null,
            FortressName: fortressName,
            TotalItemPoints: 0,
            MemberCount: members.Count,
            Members: members,
            Allies: allies);
    }

    public async Task<UnionDetail?> GetUnionDetailAsync(int unionId, CancellationToken ct = default)
    {
        if (unionId <= 0) return null;

        const string sql = """
            SELECT ID, Ally1, Ally2, Ally3, Ally4, FoundationDate
            FROM _AlliedClans WITH (NOLOCK)
            WHERE ID = @UnionId;

            SELECT g.ID AS GuildId, g.Name, CAST(g.Lvl AS INT) AS Level,
                   (SELECT COUNT(1) FROM _GuildMember gm WITH (NOLOCK) WHERE gm.GuildID = g.ID) AS MemberCount,
                   CAST(g.GatheredSP AS BIGINT) AS GatheredSp, gc.CrestBinary
            FROM _AlliedClans ac WITH (NOLOCK)
            INNER JOIN _Guild g WITH (NOLOCK) ON g.ID IN (ac.Ally1, ac.Ally2, ac.Ally3, ac.Ally4) AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            WHERE ac.ID = @UnionId
            ORDER BY g.Lvl DESC, g.GatheredSP DESC;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new { UnionId = unionId }, cancellationToken: ct));

        var ac = await multi.ReadFirstOrDefaultAsync<dynamic>();
        if (ac is null) return null;

        var guildsRaw = await multi.ReadAsync<dynamic>();
        var guilds = guildsRaw.Select(a => new UnionMemberGuild(
            (int)a.GuildId, (string)a.Name, (int)a.Level, (int)a.MemberCount, (long)a.GatheredSp,
            a.CrestBinary is byte[] acb ? GuildCrestDecoder.DecodeToBase64Png(acb) : null)).ToList();

        return new UnionDetail(
            UnionId: (int)ac.ID,
            FoundationDate: ac.FoundationDate is DateTime fd ? (DateTime?)fd : null,
            CrestBase64: guilds.FirstOrDefault()?.CrestBase64,
            TotalMembers: guilds.Sum(g => g.MemberCount),
            TotalSp: guilds.Sum(g => g.GatheredSp),
            Guilds: guilds);
    }

    public async Task<IReadOnlyList<CharacterSummaryRow>> GetCharactersByUserJidAsync(int userJid, CancellationToken ct = default)
    {
        const string sql = """
            SELECT c.CharID, c.CharName16, CAST(c.CurLevel AS INT) AS Level, c.RefObjID,
                   c.RemainGold, c.GuildID, g.Name AS GuildName,
                   CASE WHEN ou.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _User u WITH (NOLOCK)
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = u.CharID AND c.Deleted = 0
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _User ou WITH (NOLOCK) ON ou.CharID = c.CharID
            WHERE u.UserJID = @UserJid
            ORDER BY c.CurLevel DESC, c.CharID ASC
            """;
        using var conn = _db.CreateShardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new { UserJid = userJid }, cancellationToken: ct));
        return rows.Select(r => new CharacterSummaryRow(
            (int)r.CharID, (string)r.CharName16, (int)r.Level, (int)r.RefObjID,
            SroIconMapper.GetRaceCode((int)r.RefObjID), SroIconMapper.GetCharacterAvatarIcon((int)r.RefObjID),
            Convert.ToInt64(r.RemainGold), Convert.ToInt32(r.GuildID), (string?)r.GuildName,
            Convert.ToInt32(r.IsOnline) == 1)).ToList();
    }

    public async Task<CharacterBasicRow?> FindCharacterByNameAsync(string charName, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP 1 c.CharID AS CharId, ISNULL(u.UserJID, 0) AS UserJid,
                         c.CharName16 AS CharName, CAST(c.CurLevel AS INT) AS Level, c.RefObjID AS RefObjId
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            WHERE c.CharName16 = @CharName AND c.Deleted = 0
            """;
        using var conn = _db.CreateShardConnection();
        return await conn.QueryFirstOrDefaultAsync<CharacterBasicRow>(
            new CommandDefinition(sql, new { CharName = charName.Trim() }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CharacterBasicRow>> SearchCharactersAsync(string query, int limit = 20, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP (@Limit) c.CharID AS CharId, ISNULL(u.UserJID, 0) AS UserJid,
                         c.CharName16 AS CharName, CAST(c.CurLevel AS INT) AS Level, c.RefObjID AS RefObjId
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            WHERE c.Deleted = 0 AND c.CharName16 LIKE @Query
            ORDER BY c.CurLevel DESC, c.CharName16 ASC
            """;
        using var conn = _db.CreateShardConnection();
        return (await conn.QueryAsync<CharacterBasicRow>(new CommandDefinition(sql, new
        {
            Query = $"%{query?.Trim()}%", Limit = Math.Clamp(limit, 1, 50)
        }, cancellationToken: ct))).ToList();
    }

    public async Task<PagedResult<ConsignmentListing>> GetConsignmentListingsAsync(
        string? search, int? degree, string? itemType, string? sort, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        var filters = new List<string> { "om.Status = 1", "om.EndDate > GETDATE()" };
        if (!string.IsNullOrWhiteSpace(search))
            filters.Add("(om.CharName16 LIKE @Search OR rc.CodeName128 LIKE @Search)");
        if (degree is > 0)
            filters.Add("CEILING(CAST(om.ItemClass AS FLOAT) / 3.0) = @Degree");

        var where = "WHERE " + string.Join(" AND ", filters);
        var orderBy = sort?.ToLowerInvariant() switch
        {
            "price_asc" => "om.Price ASC",
            "price_desc" => "om.Price DESC",
            "plus_desc" => "ISNULL(i.OptLevel, 0) DESC, om.Price ASC",
            _ => "om.RegDate DESC"
        };

        var sql = $"""
            SELECT COUNT(1)
            FROM _OpenMarket om WITH (NOLOCK)
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = om.RefItemID
            LEFT JOIN _Items i WITH (NOLOCK) ON i.ID64 = om.ItemID
            {where};

            SELECT om.ItemID, om.RefItemID, om.CharName16, om.SellCnt, om.Price, CAST(om.ItemClass AS INT) AS ItemClass, om.RegDate, om.EndDate,
                   CAST(0 AS INT) AS Slot, ISNULL(i.ID64, CAST(0 AS BIGINT)) AS ItemId64, ISNULL(i.OptLevel, CAST(0 AS TINYINT)) AS OptLevel,
                   ISNULL(i.Variance, 0) AS Variance, ISNULL(i.Data, 0) AS Data,
                   ISNULL(bo.nOptValue, 0) AS Advance,
                   ISNULL(i.MagParam1, 0) AS MagParam1, ISNULL(i.MagParam2, 0) AS MagParam2,
                   ISNULL(i.MagParam3, 0) AS MagParam3, ISNULL(i.MagParam4, 0) AS MagParam4,
                   ISNULL(i.MagParam5, 0) AS MagParam5, ISNULL(i.MagParam6, 0) AS MagParam6,
                   ISNULL(i.MagParam7, 0) AS MagParam7, ISNULL(i.MagParam8, 0) AS MagParam8,
                   ISNULL(i.MagParam9, 0) AS MagParam9, ISNULL(i.MagParam10, 0) AS MagParam10,
                   ISNULL(i.MagParam11, 0) AS MagParam11, ISNULL(i.MagParam12, 0) AS MagParam12,
                   ISNULL(rc.CodeName128, '') AS CodeName128, ISNULL(rc.NameStrID128, '') AS NameStrID128, ISNULL(rc.AssocFileIcon128, '') AS AssocFileIcon128,
                   CAST(rc.TypeID1 AS INT) AS TypeID1, CAST(rc.TypeID2 AS INT) AS TypeID2, CAST(rc.TypeID3 AS INT) AS TypeID3, CAST(rc.TypeID4 AS INT) AS TypeID4,
                   CAST(rc.Country AS INT) AS Country, CAST(rc.Rarity AS INT) AS Rarity, CAST(rc.ReqLevel1 AS INT) AS ReqLevel1, ISNULL(rc.ReqLevelType2, -1) AS ReqLevelType2, CAST(rc.ReqLevel2 AS INT) AS ReqLevel2,
                   ISNULL(ri.MaxStack, 1) AS MaxStack, CAST(ISNULL(ri.ReqGender, 0) AS INT) AS ReqGender,
                   ISNULL(CAST(ri.Dur_L AS REAL), 0) AS Dur_L, ISNULL(CAST(ri.Dur_U AS REAL), 0) AS Dur_U,
                   ISNULL(CAST(ri.PD_L AS REAL), 0) AS PD_L, ISNULL(CAST(ri.PD_U AS REAL), 0) AS PD_U, ISNULL(CAST(ri.PDInc AS REAL), 0) AS PDInc,
                   ISNULL(CAST(ri.ER_L AS REAL), 0) AS ER_L, ISNULL(CAST(ri.ER_U AS REAL), 0) AS ER_U, ISNULL(CAST(ri.ERInc AS REAL), 0) AS ERInc,
                   ISNULL(CAST(ri.PAR_L AS REAL), 0) AS PAR_L, ISNULL(CAST(ri.PAR_U AS REAL), 0) AS PAR_U, ISNULL(CAST(ri.PARInc AS REAL), 0) AS PARInc,
                   ISNULL(CAST(ri.BR_L AS REAL), 0) AS BR_L, ISNULL(CAST(ri.BR_U AS REAL), 0) AS BR_U,
                   ISNULL(CAST(ri.MD_L AS REAL), 0) AS MD_L, ISNULL(CAST(ri.MD_U AS REAL), 0) AS MD_U, ISNULL(CAST(ri.MDInc AS REAL), 0) AS MDInc,
                   ISNULL(CAST(ri.MAR_L AS REAL), 0) AS MAR_L, ISNULL(CAST(ri.MAR_U AS REAL), 0) AS MAR_U, ISNULL(CAST(ri.MARInc AS REAL), 0) AS MARInc,
                   ISNULL(CAST(ri.PDStr_L AS REAL), 0) AS PDStr_L, ISNULL(CAST(ri.PDStr_U AS REAL), 0) AS PDStr_U,
                   ISNULL(CAST(ri.MDInt_L AS REAL), 0) AS MDInt_L, ISNULL(CAST(ri.MDInt_U AS REAL), 0) AS MDInt_U,
                   ISNULL(CAST(ri.PAttackMin_L AS REAL), 0) AS PAttackMin_L, ISNULL(CAST(ri.PAttackMin_U AS REAL), 0) AS PAttackMin_U,
                   ISNULL(CAST(ri.PAttackMax_L AS REAL), 0) AS PAttackMax_L, ISNULL(CAST(ri.PAttackMax_U AS REAL), 0) AS PAttackMax_U,
                   ISNULL(CAST(ri.PAttackInc AS REAL), 0) AS PAttackInc,
                   ISNULL(CAST(ri.MAttackMin_L AS REAL), 0) AS MAttackMin_L, ISNULL(CAST(ri.MAttackMin_U AS REAL), 0) AS MAttackMin_U,
                   ISNULL(CAST(ri.MAttackMax_L AS REAL), 0) AS MAttackMax_L, ISNULL(CAST(ri.MAttackMax_U AS REAL), 0) AS MAttackMax_U,
                   ISNULL(CAST(ri.MAttackInc AS REAL), 0) AS MAttackInc,
                   ISNULL(CAST(ri.PAStrMin_L AS REAL), 0) AS PAStrMin_L, ISNULL(CAST(ri.PAStrMin_U AS REAL), 0) AS PAStrMin_U,
                   ISNULL(CAST(ri.PAStrMax_L AS REAL), 0) AS PAStrMax_L, ISNULL(CAST(ri.PAStrMax_U AS REAL), 0) AS PAStrMax_U,
                   ISNULL(CAST(ri.MAInt_Min_L AS REAL), 0) AS MAInt_Min_L, ISNULL(CAST(ri.MAInt_Min_U AS REAL), 0) AS MAInt_Min_U,
                   ISNULL(CAST(ri.MAInt_Max_L AS REAL), 0) AS MAInt_Max_L, ISNULL(CAST(ri.MAInt_Max_U AS REAL), 0) AS MAInt_Max_U,
                   ISNULL(CAST(ri.HR_L AS REAL), 0) AS HR_L, ISNULL(CAST(ri.HR_U AS REAL), 0) AS HR_U, ISNULL(CAST(ri.HRInc AS REAL), 0) AS HRInc,
                   ISNULL(CAST(ri.CHR_L AS REAL), 0) AS CHR_L, ISNULL(CAST(ri.CHR_U AS REAL), 0) AS CHR_U
            FROM _OpenMarket om WITH (NOLOCK)
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = om.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _Items i WITH (NOLOCK) ON i.ID64 = om.ItemID
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            {where}
            ORDER BY {orderBy}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            Search = $"%{search?.Trim()}%", Degree = degree, Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var rows = await multi.ReadAsync<dynamic>();
        var items = new List<ConsignmentListing>();
        foreach (var r in rows)
        {
            string code = (string)r.CodeName128;
            int cls = Convert.ToInt32(r.ItemClass);
            items.Add(new ConsignmentListing(
                ItemId: Convert.ToInt64(r.ItemID),
                RefItemId: Convert.ToInt32(r.RefItemID),
                SellerName: (string)r.CharName16,
                CodeName: code,
                Name: _loc.Resolve((string?)r.NameStrID128, code),
                IconUrl: SroIconMapper.NormalizeItemIcon((string?)r.AssocFileIcon128),
                OptLevel: Convert.ToInt32(r.OptLevel),
                Advance: Convert.ToInt32(r.Advance),
                Quantity: Convert.ToInt32(r.SellCnt),
                Price: Convert.ToInt64(r.Price),
                ItemClass: cls,
                Degree: SroReferenceData.GetDegreeLabel(cls),
                SoxType: SroReferenceData.GetSoxType(code, cls),
                RegDate: (DateTime)r.RegDate,
                EndDate: (DateTime)r.EndDate,
                Stats: null));
        }

        return new PagedResult<ConsignmentListing>(items, total, page, pageSize);
    }

    public async Task<IReadOnlyList<RawShardScheduleRow>> GetSchedulesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT ScheduleIdx,
                   ScheduleDefineIdx,
                   CAST(MainInterval_Type AS INT) AS MainInterval_Type,
                   CAST(SubInterval_DayOfWeek AS INT) AS SubInterval_DayOfWeek,
                   CAST(SubInterval_StartTimeHour AS INT) AS SubInterval_StartTimeHour,
                   CAST(SubInterval_StartTimeMinute AS INT) AS SubInterval_StartTimeMinute,
                   CAST(SubInterval_StartTimeSecond AS INT) AS SubInterval_StartTimeSecond,
                   CAST(SubInterval_DurationSecond AS INT) AS SubInterval_DurationSecond,
                   Description
            FROM _Schedule WITH (NOLOCK)
            WHERE ScheduleDefineIdx IN (2, 4, 7, 9, 10, 12, 13, 14, 17, 19, 21, 23, 49, 50)
            """;
        using var conn = _db.CreateShardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, cancellationToken: ct));
        var list = new List<RawShardScheduleRow>();
        foreach (var r in rows)
        {
            int idx = Convert.ToInt32(r.ScheduleIdx ?? 0);
            int defIdx = Convert.ToInt32(r.ScheduleDefineIdx ?? 0);
            byte mainType = (byte)Math.Clamp(Convert.ToInt32(r.MainInterval_Type ?? 0), 0, 255);
            byte? dow = r.SubInterval_DayOfWeek is null ? null : (byte)Math.Clamp(Convert.ToInt32(r.SubInterval_DayOfWeek), 0, 255);
            byte? hr = r.SubInterval_StartTimeHour is null ? null : (byte)Math.Clamp(Convert.ToInt32(r.SubInterval_StartTimeHour), 0, 255);
            byte? min = r.SubInterval_StartTimeMinute is null ? null : (byte)Math.Clamp(Convert.ToInt32(r.SubInterval_StartTimeMinute), 0, 255);
            byte? sec = r.SubInterval_StartTimeSecond is null ? null : (byte)Math.Clamp(Convert.ToInt32(r.SubInterval_StartTimeSecond), 0, 255);
            int? dur = r.SubInterval_DurationSecond is null ? null : Convert.ToInt32(r.SubInterval_DurationSecond);
            string? desc = r.Description as string;
            list.Add(new RawShardScheduleRow(idx, defIdx, mainType, dow, hr, min, sec, dur, desc));
        }
        return list;
    }

    public async Task<IReadOnlyList<MapPlayerLocation>> GetOnlineMapPlayersAsync(CancellationToken ct = default)
    {
        const string sql = $"""
            SELECT c.CharID AS CharId, c.CharName16 AS CharName, CAST(c.CurLevel AS INT) AS Level,
                   c.RefObjID AS RefObjId, ISNULL(tj.JobType, 0) AS JobType,
                   c.LatestRegion AS RegionId, c.PosX, c.PosY, c.PosZ, c.WorldID AS WorldId
            FROM _User u WITH (NOLOCK)
            INNER JOIN _Char c WITH (NOLOCK) ON c.CharID = u.CharID AND c.Deleted = 0
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            WHERE 1=1 {NonGmCharFilter}
            """;
        using var conn = _db.CreateShardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, cancellationToken: ct));
        return rows.Select(r => new MapPlayerLocation(
            (int)r.CharId, (string)r.CharName, (int)r.Level, (int)r.RefObjId,
            SroIconMapper.GetRaceCode((int)r.RefObjId), Convert.ToInt32(r.JobType),
            Convert.ToInt16(r.RegionId), Convert.ToSingle(r.PosX), Convert.ToSingle(r.PosY),
            Convert.ToSingle(r.PosZ), Convert.ToInt16(r.WorldId))).ToList();
    }

    public async Task<IReadOnlyList<FortressOwnershipRow>> GetFortressOwnershipAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT sf.FortressID, sf.GuildID, g.Name AS GuildName, sf.TaxRatio, sf.Tax, sf.OccupyCount
            FROM _SiegeFortress sf WITH (NOLOCK)
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = sf.GuildID AND g.ID > 0
            ORDER BY sf.FortressID
            """;
        using var conn = _db.CreateShardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, cancellationToken: ct));
        var list = new List<FortressOwnershipRow>();
        foreach (var r in rows)
        {
            int fid = Convert.ToInt32(r.FortressID ?? 0);
            int gid = Convert.ToInt32(r.GuildID ?? 0);
            string? gname = r.GuildName as string;
            int taxRatio = Convert.ToInt32(r.TaxRatio ?? 0);
            long tax = Convert.ToInt64(r.Tax ?? 0);
            int occ = Convert.ToInt32(r.OccupyCount ?? 0);
            string fname = SroReferenceData.FortressNames.TryGetValue(fid, out var fn) ? fn : $"Fortress #{fid}";
            string iconUrl = SroIconMapper.GetFortressIcon(fid);
            list.Add(new FortressOwnershipRow(fid, fname, iconUrl, gid, gname, taxRatio, tax, occ));
        }
        return list;
    }

    public async Task<PagedResult<AdminPlayerSummary>> SearchAdminPlayersAsync(string? query, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (page - 1) * pageSize;
        var filter = string.IsNullOrWhiteSpace(query)
            ? string.Empty
            : "AND (c.CharName16 LIKE @Query OR acc.StrUserID LIKE @Query)";

        var sql = $"""
            SELECT COUNT(1)
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.TB_User acc WITH (NOLOCK) ON acc.JID = u.UserJID
            WHERE c.Deleted = 0 {filter};

            SELECT c.CharID AS CharId, c.CharName16 AS CharName, ISNULL(u.UserJID, 0) AS UserJid,
                   acc.StrUserID AS Username, CAST(c.CurLevel AS INT) AS Level, c.RefObjID AS RefObjId,
                   g.Name AS GuildName, c.RemainGold AS Gold, ISNULL(sk.silk_own, 0) AS SilkOwn,
                   CASE WHEN u.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline, c.LastLogout
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _User u WITH (NOLOCK) ON u.CharID = c.CharID
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.TB_User acc WITH (NOLOCK) ON acc.JID = u.UserJID
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.SK_Silk sk WITH (NOLOCK) ON sk.JID = u.UserJID
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            WHERE c.Deleted = 0 {filter}
            ORDER BY c.CurLevel DESC, c.CharID DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            Query = $"%{query?.Trim()}%", Offset = offset, PageSize = pageSize
        }, cancellationToken: ct));

        var total = await multi.ReadSingleAsync<int>();
        var rows = await multi.ReadAsync<dynamic>();
        var items = rows.Select(r => new AdminPlayerSummary(
            (int)r.CharId, (string)r.CharName, (int)r.UserJid, (string?)r.Username,
            (int)r.Level, (int)r.RefObjId, SroIconMapper.GetRaceCode((int)r.RefObjId),
            (string?)r.GuildName, Convert.ToInt64(r.Gold), Convert.ToInt32(r.SilkOwn),
            Convert.ToInt32(r.IsOnline) == 1, r.LastLogout is DateTime dt ? (DateTime?)dt : null)).ToList();

        return new PagedResult<AdminPlayerSummary>(items, total, page, pageSize);
    }

    /// <summary>
    /// Single-round-trip GM inspector using batched QueryMultipleAsync (eliminates legacy 480+ N+1 queries!).
    /// </summary>
    public async Task<AdminPlayerInspection?> GetAdminPlayerInspectionAsync(int charId, CancellationToken ct = default)
    {
        const string sql = $"""
            DECLARE @UserJid INT = ISNULL((SELECT TOP 1 UserJID FROM _User WITH (NOLOCK) WHERE CharID = @CharId), 0);

            -- 1. Core char + account + silk
            SELECT c.CharID, c.CharName16, c.RefObjID, c.CurLevel, c.MaxLevel, c.ExpOffset,
                   c.Strength, c.Intellect, c.HP, c.MP, c.RemainGold, c.RemainSkillPoint,
                   c.DailyPK, c.TotalPK, c.GuildID, c.LatestRegion, c.LastLogout,
                   g.Name AS GuildName, gc.CrestBinary,
                   ISNULL(tj.JobType, 0) AS JobType, ISNULL(tj.Level, 0) AS JobLevel,
                   @UserJid AS UserJid, acc.StrUserID AS Username, e.EmailAddr AS Email,
                   ISNULL(sk.silk_own, 0) AS SilkOwn, ISNULL(sk.silk_gift, 0) AS SilkGift,
                   ISNULL(sk.silk_point, 0) AS SilkPoint, ISNULL(sk.silk_own_premium, 0) AS SilkOwnPremium,
                   ISNULL(vip.VIPLv, 0) AS VipLevel,
                   CASE WHEN ou.CharID IS NOT NULL THEN 1 ELSE 0 END AS IsOnline
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            LEFT JOIN _GuildCrest gc WITH (NOLOCK) ON gc.GuildID = g.ID
            LEFT JOIN _CharTrijob tj WITH (NOLOCK) ON tj.CharID = c.CharID
            LEFT JOIN _User ou WITH (NOLOCK) ON ou.CharID = c.CharID
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.TB_User acc WITH (NOLOCK) ON acc.JID = @UserJid
            LEFT JOIN SILKROAD_R_ACCOUNT.dbo.SK_Silk sk WITH (NOLOCK) ON sk.JID = @UserJid
            LEFT JOIN GB_JoymaxPortal.dbo.MU_Email e WITH (NOLOCK) ON e.JID = acc.PortalJID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_VIP_Info vip WITH (NOLOCK) ON vip.JID = acc.PortalJID
            WHERE c.CharID = @CharId AND c.Deleted = 0;

            -- 2. Masteries
            SELECT MasteryID, Level FROM _CharSkillMastery WITH (NOLOCK) WHERE CharID = @CharId AND Level > 0;

            -- 3. Entire Inventory (equipped + bag)
            SELECT {ItemSelectCols}
            FROM _Inventory inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.CharID = @CharId
            ORDER BY inv.Slot;

            -- 4. Avatar Inventory
            SELECT {ItemSelectCols}
            FROM _InventoryForAvatar inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.CharID = @CharId
            ORDER BY inv.Slot;

            -- 5. Chest (Storage)
            SELECT {ItemSelectCols}
            FROM _Chest inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.UserJID = @UserJid AND @UserJid > 0
            ORDER BY inv.Slot;

            -- 6. Pets
            SELECT p.ID AS CosId, p.CharName, CAST(p.Lvl AS INT) AS Level, p.RefCharID AS RefCharId,
                   rc.CodeName128 AS CodeName, rc.NameStrID128, CAST(p.State AS INT) AS State,
                   (SELECT COUNT(1) FROM _InvCOS ic WITH (NOLOCK) WHERE ic.COSID = p.ID AND ic.ItemID > 0) AS ItemCount
            FROM _CharCOS p WITH (NOLOCK)
            LEFT JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = p.RefCharID
            WHERE p.OwnerCharID = @CharId;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new { CharId = charId }, cancellationToken: ct));

        var core = await multi.ReadFirstOrDefaultAsync<dynamic>();
        if (core is null) return null;

        var masteriesRaw = await multi.ReadAsync<MasteryRow>();
        var invRaw = (await multi.ReadAsync<RawItemRow>()).ToList();
        var avatarRaw = await multi.ReadAsync<RawItemRow>();
        var chestRaw = await multi.ReadAsync<RawItemRow>();
        var petsRaw = await multi.ReadAsync<dynamic>();

        var masteries = masteriesRaw.Select(m => new CharacterMastery(
            m.MasteryID, SroReferenceData.GetMasteryName(m.MasteryID),
            SroIconMapper.NormalizeMasteryIcon(m.MasteryID), m.Level)).ToList();

        var allInv = invRaw.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();
        var equipped = allInv.Where(i => i.Slot <= 12).ToList();
        var bag = allInv.Where(i => i.Slot > 12).ToList();
        var avatars = avatarRaw.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();
        var chest = chestRaw.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();
        var pets = petsRaw.Select(p => new PetSummary(
            (int)p.CosId, (string?)p.CharName, (int)p.Level, (int)p.RefCharId,
            (string)(p.CodeName ?? string.Empty),
            _loc.Resolve((string?)p.NameStrID128, (string?)p.CodeName),
            (int)p.State, (int)p.ItemCount)).ToList();

        int refObjId = (int)core.RefObjID;
        int jobType = Convert.ToInt32(core.JobType);
        int vipLevel = Convert.ToInt32(core.VipLevel);

        var profile = new CharacterProfile(
            CharId: (int)core.CharID, CharName: (string)core.CharName16, RefObjId: refObjId,
            Race: SroIconMapper.GetRaceCode(refObjId), RaceIcon: SroIconMapper.GetRaceIcon(refObjId),
            AvatarIcon: SroIconMapper.GetCharacterAvatarIcon(refObjId),
            Level: Convert.ToInt32(core.CurLevel), MaxLevel: Convert.ToInt32(core.MaxLevel),
            ExpOffset: Convert.ToInt64(core.ExpOffset), Strength: Convert.ToInt32(core.Strength),
            Intellect: Convert.ToInt32(core.Intellect), Hp: Convert.ToInt32(core.HP), Mp: Convert.ToInt32(core.MP),
            RemainGold: Convert.ToInt64(core.RemainGold), RemainSkillPoint: Convert.ToInt32(core.RemainSkillPoint),
            DailyPk: Convert.ToInt32(core.DailyPK), TotalPk: Convert.ToInt32(core.TotalPK),
            GuildId: Convert.ToInt32(core.GuildID), GuildName: (string?)core.GuildName,
            GuildCrestBase64: core.CrestBinary is byte[] cb ? GuildCrestDecoder.DecodeToBase64Png(cb) : null,
            JobType: jobType, JobName: SroIconMapper.GetJobName(jobType), JobIcon: SroIconMapper.GetJobIcon(jobType),
            JobLevel: Convert.ToInt32(core.JobLevel), HonorPoints: 0, HonorRank: 0, HonorIcon: string.Empty,
            VipLevel: vipLevel, VipIcon: SroIconMapper.GetVipBadgeIcon(vipLevel),
            ItemPoints: equipped.Sum(e => e.ItemPoints), UniqueKills: 0, PvpKills: 0, PvpDeaths: 0, JobKills: 0,
            IsOnline: Convert.ToInt32(core.IsOnline) == 1, LatestRegion: Convert.ToInt32(core.LatestRegion),
            LastLogout: core.LastLogout is DateTime dt ? (DateTime?)dt : null,
            Masteries: masteries, Equipment: equipped, Avatars: avatars, JobEquipment: Array.Empty<EquipmentItem>());

        return new AdminPlayerInspection(
            Profile: profile,
            UserJid: Convert.ToInt32(core.UserJid),
            Username: (string?)core.Username,
            Email: (string?)core.Email,
            SilkOwn: Convert.ToInt32(core.SilkOwn),
            SilkGift: Convert.ToInt32(core.SilkGift),
            SilkPoint: Convert.ToInt32(core.SilkPoint),
            SilkOwnPremium: Convert.ToInt32(core.SilkOwnPremium),
            StorageGold: 0,
            Inventory: bag,
            Chest: chest,
            Pets: pets);
    }

    public async Task<IReadOnlyList<EquipmentItem>> GetPetInventoryAsync(int cosId, CancellationToken ct = default)
    {
        const string sql = $"""
            SELECT {ItemSelectCols}
            FROM _InvCOS inv WITH (NOLOCK)
            INNER JOIN _Items i WITH (NOLOCK) ON i.ID64 = inv.ItemID AND inv.ItemID > 0
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = i.RefItemID
            INNER JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            LEFT JOIN _BindingOptionWithItem bo WITH (NOLOCK) ON bo.nItemDBID = i.ID64 AND bo.bOptType = 2
            WHERE inv.COSID = @CosId
            ORDER BY inv.Slot
            """;
        using var conn = _db.CreateShardConnection();
        var rows = await conn.QueryAsync<RawItemRow>(new CommandDefinition(sql, new { CosId = cosId }, cancellationToken: ct));
        return rows.Select(r => SroItemStatsDecoder.MapEquipmentItem(r, _loc)).ToList();
    }

    public async Task<IReadOnlyList<AdminItemSearchResult>> SearchRefItemsAsync(string query, int limit = 50, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var locKeys = _loc.SearchKeysByText(query, "SN_ITEM_", limit).ToList();

        const string sql = """
            SELECT TOP (@Limit) rc.ID AS RefItemId, rc.CodeName128 AS CodeName, rc.NameStrID128,
                   rc.AssocFileIcon128, rc.ReqLevel1 AS ReqLevel, ISNULL(ri.ItemClass, 0) AS ItemClass,
                   ISNULL(ri.MaxStack, 1) AS MaxStack, rc.TypeID1, rc.TypeID2, rc.TypeID3, rc.TypeID4, rc.Rarity
            FROM _RefObjCommon rc WITH (NOLOCK)
            LEFT JOIN _RefObjItem ri WITH (NOLOCK) ON ri.ID = rc.Link
            WHERE rc.Service = 1 AND rc.TypeID1 = 3
              AND (rc.CodeName128 LIKE @Query OR rc.NameStrID128 IN @Keys)
            ORDER BY rc.ReqLevel1 DESC, rc.ID ASC
            """;

        using var conn = _db.CreateShardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new
        {
            Query = $"%{query.Trim()}%",
            Keys = locKeys.Count > 0 ? locKeys : ["__NO_MATCH__"],
            Limit = Math.Clamp(limit, 1, 100)
        }, cancellationToken: ct));

        return rows.Select(r => new AdminItemSearchResult(
            (int)r.RefItemId, (string)r.CodeName,
            _loc.Resolve((string?)r.NameStrID128, (string)r.CodeName),
            SroIconMapper.NormalizeItemIcon((string?)r.AssocFileIcon128),
            Convert.ToInt32(r.ReqLevel), Convert.ToInt32(r.ItemClass), Convert.ToInt32(r.MaxStack),
            Convert.ToInt32(r.TypeID1), Convert.ToInt32(r.TypeID2), Convert.ToInt32(r.TypeID3),
            Convert.ToInt32(r.TypeID4), Convert.ToInt32(r.Rarity))).ToList();
    }

    public async Task<IReadOnlyList<DropEntry>> SearchDropsByRefItemIdsAsync(IReadOnlyList<int> refItemIds, int? monsterRefObjId, int limit = 100, CancellationToken ct = default)
    {
        var maxRows = Math.Clamp(limit, 1, 200);
        var hasItems = refItemIds.Count > 0;
        var hasMob = monsterRefObjId is > 0;

        var directFilters = new List<string>();
        if (hasItems) directFilters.Add("d.RefItemID IN @RefItemIds");
        if (hasMob) directFilters.Add("d.RefMonsterID = @MonsterRefObjId");
        var directWhere = directFilters.Count > 0 ? "WHERE " + string.Join(" AND ", directFilters) : string.Empty;

        var groupFilters = new List<string> { "r.Service = 1", "g.Service = 1" };
        if (hasItems) groupFilters.Add("g.RefItemID IN @RefItemIds");
        if (hasMob) groupFilters.Add("r.RefMonsterID = @MonsterRefObjId");

        var mdFilters = new List<string> { "md.ShardId = @ShardId" };
        if (hasItems) mdFilters.Add("md.RefItemId IN @RefItemIds");
        if (hasMob) mdFilters.Add("md.MonsterRefObjId = @MonsterRefObjId");

        var sql = $"""
            ;WITH AllDrops AS (
                SELECT d.RefMonsterID AS MonsterRefObjId,
                       d.RefItemID AS RefItemId,
                       CAST(ISNULL(d.DropAmountMin, 1) AS INT) AS MinQuantity,
                       CAST(ISNULL(d.DropAmountMax, 1) AS INT) AS MaxQuantity,
                       1 AS MinDropCount,
                       1 AS MaxDropCount,
                       CAST(ISNULL(d.DropRatio, 0) * 100.0 AS FLOAT) AS DropChancePercent,
                       N'Direct Drop' AS DropSource,
                       0 AS SortRank
                FROM dbo._RefMonster_AssignedItemDrop d WITH (NOLOCK)
                {directWhere}

                UNION ALL

                SELECT r.RefMonsterID AS MonsterRefObjId,
                       g.RefItemID AS RefItemId,
                       CAST(ISNULL(r.DropAmountMin, 1) AS INT) AS MinQuantity,
                       CAST(ISNULL(r.DropAmountMax, 1) AS INT) AS MaxQuantity,
                       CAST(ISNULL(r.DropAmountMin, 0) AS INT) AS MinDropCount,
                       CAST(ISNULL(r.DropAmountMax, 1) AS INT) AS MaxDropCount,
                       CAST(ISNULL(r.DropRatio, 0) * 100.0 * CASE WHEN ISNULL(g.SelectRatio, 1.0) > 0 AND ISNULL(g.SelectRatio, 1.0) < 1.0 THEN g.SelectRatio ELSE 1.0 END AS FLOAT) AS DropChancePercent,
                       ISNULL(NULLIF(r.ItemGroupCodeName128, ''), N'Drop Group') AS DropSource,
                       1 AS SortRank
                FROM dbo._RefMonster_AssignedItemRndDrop r WITH (NOLOCK)
                INNER JOIN dbo._RefDropItemGroup g WITH (NOLOCK) ON g.RefItemGroupID = r.RefItemGroupID
                WHERE {string.Join(" AND ", groupFilters)}

                UNION ALL

                SELECT md.MonsterRefObjId,
                       md.RefItemId,
                       CAST(md.MinQuantity AS INT) AS MinQuantity,
                       CAST(md.MaxQuantity AS INT) AS MaxQuantity,
                       CAST(md.MinDropCount AS INT) AS MinDropCount,
                       CAST(md.MaxDropCount AS INT) AS MaxDropCount,
                       CAST(NULL AS FLOAT) AS DropChancePercent,
                       N'Custom Drop' AS DropSource,
                       0 AS SortRank
                FROM SILKROAD_R_VANGUARD.World.MonsterDrop md WITH (NOLOCK)
                WHERE {string.Join(" AND ", mdFilters)}
            )
            SELECT TOP (@Limit)
                   a.MonsterRefObjId,
                   rm.CodeName128 AS MobCode,
                   rm.NameStrID128 AS MobNameStr,
                   ISNULL(CAST(ch.Lvl AS INT), 0) AS MobLevel,
                   ISNULL(CAST(rm.Rarity AS INT), 0) AS MobRarity,
                   a.RefItemId,
                   ri.CodeName128 AS ItemCode,
                   ri.NameStrID128 AS ItemNameStr,
                   ri.AssocFileIcon128 AS ItemIcon,
                   a.MinQuantity,
                   a.MaxQuantity,
                   a.MinDropCount,
                   a.MaxDropCount,
                   a.DropChancePercent,
                   a.DropSource
            FROM AllDrops a
            INNER JOIN dbo._RefObjCommon rm WITH (NOLOCK) ON rm.ID = a.MonsterRefObjId AND rm.Service = 1
            LEFT JOIN dbo._RefObjChar ch WITH (NOLOCK) ON ch.ID = rm.Link
            INNER JOIN dbo._RefObjCommon ri WITH (NOLOCK) ON ri.ID = a.RefItemId AND ri.Service = 1
            ORDER BY a.SortRank ASC, ISNULL(a.DropChancePercent, 0) DESC, ISNULL(ch.Lvl, 0) DESC, a.RefItemId ASC
            """;

        using var conn = _db.CreateShardConnection();
        var rows = (await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new
        {
            ShardId = _shardId,
            RefItemIds = hasItems ? refItemIds : [0],
            MonsterRefObjId = monsterRefObjId,
            Limit = maxRows
        }, cancellationToken: ct))).ToList();

        var results = rows.Select(r =>
        {
            double? pct = r.DropChancePercent is null ? null : Math.Round(Convert.ToDouble(r.DropChancePercent), 4);
            var rawSource = (string)(r.DropSource ?? "Drop");
            var prettySource = FormatDropSource(rawSource);
            return new DropEntry(
                (int)r.MonsterRefObjId,
                (string)(r.MobCode ?? string.Empty),
                _loc.Resolve((string?)r.MobNameStr, (string?)r.MobCode),
                Convert.ToInt32(r.MobLevel ?? 0),
                Convert.ToInt32(r.MobRarity ?? 0),
                (int)r.RefItemId,
                (string)(r.ItemCode ?? string.Empty),
                _loc.Resolve((string?)r.ItemNameStr, (string?)r.ItemCode),
                SroIconMapper.NormalizeItemIcon((string?)r.ItemIcon),
                Math.Max(1, Convert.ToInt32(r.MinQuantity ?? 1)),
                Math.Max(1, Convert.ToInt32(r.MaxQuantity ?? 1)),
                Convert.ToInt32(r.MinDropCount ?? 0),
                Convert.ToInt32(r.MaxDropCount ?? 1),
                pct,
                prettySource);
        }).ToList();

        // Level-based world drops when inspecting a specific monster
        if (hasMob && results.Count < maxRows)
        {
            var mobInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(new CommandDefinition("""
                SELECT rm.ID AS MobId, rm.CodeName128 AS MobCode, rm.NameStrID128 AS MobNameStr,
                       ISNULL(CAST(ch.Lvl AS INT), 0) AS MobLevel, ISNULL(CAST(rm.Rarity AS INT), 0) AS MobRarity
                FROM dbo._RefObjCommon rm WITH (NOLOCK)
                LEFT JOIN dbo._RefObjChar ch WITH (NOLOCK) ON ch.ID = rm.Link
                WHERE rm.ID = @MobId AND rm.Service = 1
                """, new { MobId = monsterRefObjId!.Value }, cancellationToken: ct));

            if (mobInfo is not null)
            {
                int mobLvl = Convert.ToInt32(mobInfo.MobLevel ?? 0);
                if (mobLvl > 0)
                {
                    var mobCode = (string)(mobInfo.MobCode ?? string.Empty);
                    var mobName = _loc.Resolve((string?)mobInfo.MobNameStr, mobCode);
                    var mobRarity = Convert.ToInt32(mobInfo.MobRarity ?? 0);
                    var worldDrops = await GetLevelWorldDropsAsync(conn, monsterRefObjId!.Value, mobCode, mobName, mobLvl, mobRarity, refItemIds, maxRows - results.Count, ct);
                    results.AddRange(worldDrops);
                }
            }
        }
        // Item -> Monster fallback for level-banded world drop items (e.g. Intensifying Elixirs)
        else if (hasItems && !hasMob && results.Count < 5)
        {
            var assignRows = (await conn.QueryAsync<dynamic>(new CommandDefinition("""
                SELECT DISTINCT a.AssignedGroup, a.RefItemID, ri.CodeName128 AS ItemCode,
                       ri.NameStrID128 AS ItemNameStr, ri.AssocFileIcon128 AS ItemIcon
                FROM dbo._RefDropItemAssign a WITH (NOLOCK)
                INNER JOIN dbo._RefObjCommon ri WITH (NOLOCK) ON ri.ID = a.RefItemID AND ri.Service = 1
                WHERE a.Service = 1 AND a.RefItemID IN @RefItemIds
                  AND ri.CodeName128 LIKE '%REINFORCE_RECIPE%'
                """, new { RefItemIds = refItemIds }, cancellationToken: ct))).ToList();

            foreach (var ar in assignRows.Take(4))
            {
                var itemCode = (string)(ar.ItemCode ?? string.Empty);
                int assignedGrp = Convert.ToInt32(ar.AssignedGroup ?? 1);
                var (minLvl, maxLvl) = GetElixirLevelBand(itemCode, assignedGrp);
                var bandMobs = (await conn.QueryAsync<dynamic>(new CommandDefinition("""
                    SELECT TOP 15 rm.ID AS MobId, rm.CodeName128 AS MobCode, rm.NameStrID128 AS MobNameStr,
                           CAST(ch.Lvl AS INT) AS MobLevel, ISNULL(CAST(rm.Rarity AS INT), 0) AS MobRarity,
                           ISNULL((SELECT MAX(v) FROM (VALUES (r.ProbGroup1),(r.ProbGroup2),(r.ProbGroup3)) AS t(v)), 0) * 100.0 AS DropPct
                    FROM dbo._RefObjCommon rm WITH (NOLOCK)
                    INNER JOIN dbo._RefObjChar ch WITH (NOLOCK) ON ch.ID = rm.Link
                    LEFT JOIN dbo._RefDropClassSel_Reinforce r WITH (NOLOCK) ON r.MonLevel = ch.Lvl
                    WHERE rm.Service = 1 AND rm.TypeID1 = 1 AND rm.TypeID2 = 2
                      AND rm.CodeName128 NOT LIKE '%_CLON%' AND rm.CodeName128 NOT LIKE '%TEST%'
                      AND ch.Lvl BETWEEN @MinLvl AND @MaxLvl
                    ORDER BY rm.Rarity DESC, ch.Lvl DESC, rm.ID ASC
                    """, new { MinLvl = minLvl, MaxLvl = maxLvl }, cancellationToken: ct))).ToList();

                foreach (var bm in bandMobs)
                {
                    if (results.Count >= maxRows) break;
                    double pct = Math.Round(Convert.ToDouble(bm.DropPct ?? 0), 4);
                    results.Add(new DropEntry(
                        (int)bm.MobId,
                        (string)(bm.MobCode ?? string.Empty),
                        _loc.Resolve((string?)bm.MobNameStr, (string?)bm.MobCode),
                        Convert.ToInt32(bm.MobLevel ?? 0),
                        Convert.ToInt32(bm.MobRarity ?? 0),
                        (int)ar.RefItemID,
                        itemCode,
                        _loc.Resolve((string?)ar.ItemNameStr, itemCode),
                        SroIconMapper.NormalizeItemIcon((string?)ar.ItemIcon),
                        1, 1, 0, 1,
                        pct > 0 ? pct : (double?)null,
                        $"Lv.{minLvl}–{maxLvl} World Drop"));
                }
            }
        }

        return results;
    }

    private async Task<List<DropEntry>> GetLevelWorldDropsAsync(
        System.Data.IDbConnection conn,
        int mobId, string mobCode, string mobName, int mobLvl, int mobRarity,
        IReadOnlyList<int> filterRefItemIds, int remaining, CancellationToken ct)
    {
        var list = new List<DropEntry>();
        if (remaining <= 0) return list;

        // 1. Level-matched Elixirs (_RefDropClassSel_Reinforce)
        var reinf = await conn.QueryFirstOrDefaultAsync<dynamic>(new CommandDefinition(
            "SELECT ProbGroup1, ProbGroup2, ProbGroup3 FROM dbo._RefDropClassSel_Reinforce WITH (NOLOCK) WHERE MonLevel = @Lvl",
            new { Lvl = mobLvl }, cancellationToken: ct));

        if (reinf is not null)
        {
            double reinfPct = Math.Max(Math.Max(Convert.ToDouble(reinf.ProbGroup1 ?? 0), Convert.ToDouble(reinf.ProbGroup2 ?? 0)), Convert.ToDouble(reinf.ProbGroup3 ?? 0)) * 100.0;
            if (reinfPct > 0)
            {
                int elixirGroup = mobLvl switch
                {
                    >= 65 and <= 76 => 8,
                    >= 77 and <= 87 => 9,
                    >= 88 and <= 98 => 10,
                    >= 99 and <= 110 => 11,
                    _ => 1
                };
                var itemFilter = filterRefItemIds.Count > 0 ? "AND a.RefItemID IN @RefItemIds" : string.Empty;
                var elixirs = await conn.QueryAsync<dynamic>(new CommandDefinition($"""
                    SELECT ri.ID AS RefItemId, ri.CodeName128 AS ItemCode, ri.NameStrID128 AS ItemNameStr, ri.AssocFileIcon128 AS ItemIcon
                    FROM dbo._RefDropItemAssign a WITH (NOLOCK)
                    INNER JOIN dbo._RefObjCommon ri WITH (NOLOCK) ON ri.ID = a.RefItemID AND ri.Service = 1
                    WHERE a.Service = 1 AND a.AssignedGroup = @Grp AND ri.CodeName128 LIKE '%REINFORCE_RECIPE%' {itemFilter}
                    ORDER BY ri.ID ASC
                    """, new { Grp = elixirGroup, RefItemIds = filterRefItemIds.Count > 0 ? filterRefItemIds : [0] }, cancellationToken: ct));

                foreach (var e in elixirs)
                {
                    if (list.Count >= remaining) break;
                    list.Add(new DropEntry(
                        mobId, mobCode, mobName, mobLvl, mobRarity,
                        (int)e.RefItemId, (string)(e.ItemCode ?? string.Empty),
                        _loc.Resolve((string?)e.ItemNameStr, (string?)e.ItemCode),
                        SroIconMapper.NormalizeItemIcon((string?)e.ItemIcon),
                        1, 1, 0, 1,
                        Math.Round(reinfPct, 4),
                        $"Lv.{mobLvl} World Drop"));
                }
            }
        }

        // 2. Magic Stones (_RefDropClassSel_Alchemy_MagicStone)
        if (list.Count < remaining && filterRefItemIds.Count == 0)
        {
            var ms = await conn.QueryFirstOrDefaultAsync<dynamic>(new CommandDefinition(
                "SELECT * FROM dbo._RefDropClassSel_Alchemy_MagicStone WITH (NOLOCK) WHERE MonLevel = @Lvl",
                new { Lvl = mobLvl }, cancellationToken: ct));
            if (ms is IDictionary<string, object> dict)
            {
                double bestPct = 0;
                int bestDeg = 0;
                for (int i = 1; i <= 20; i++)
                {
                    if (dict.TryGetValue($"ProbGroup{i}", out var v) && v is not null)
                    {
                        double p = Convert.ToDouble(v) * 100.0;
                        if (p > bestPct) { bestPct = p; bestDeg = i; }
                    }
                }
                if (bestPct > 0)
                {
                    var degStr = bestDeg.ToString("D2");
                    var stones = await conn.QueryAsync<dynamic>(new CommandDefinition("""
                        SELECT TOP 6 ID AS RefItemId, CodeName128 AS ItemCode, NameStrID128 AS ItemNameStr, AssocFileIcon128 AS ItemIcon
                        FROM dbo._RefObjCommon WITH (NOLOCK)
                        WHERE Service = 1 AND CodeName128 LIKE @Pat AND CodeName128 NOT LIKE '%PRE_%' AND CodeName128 NOT LIKE '%MALL_%'
                        ORDER BY ID ASC
                        """, new { Pat = $"ITEM_ETC_ARCHEMY_MAGICSTONE_%_{degStr}" }, cancellationToken: ct));
                    foreach (var s in stones)
                    {
                        if (list.Count >= remaining) break;
                        list.Add(new DropEntry(
                            mobId, mobCode, mobName, mobLvl, mobRarity,
                            (int)s.RefItemId, (string)(s.ItemCode ?? string.Empty),
                            _loc.Resolve((string?)s.ItemNameStr, (string?)s.ItemCode),
                            SroIconMapper.NormalizeItemIcon((string?)s.ItemIcon),
                            1, 1, 0, 1,
                            Math.Round(bestPct, 4),
                            $"Lv.{mobLvl} Alchemy Drop"));
                    }
                }
            }
        }

        // 3. Rare / SOX Equipment summary (_RefDropClassSel_RareEquip)
        if (list.Count < remaining && filterRefItemIds.Count == 0)
        {
            var rare = await conn.QueryFirstOrDefaultAsync<dynamic>(new CommandDefinition(
                "SELECT * FROM dbo._RefDropClassSel_RareEquip WITH (NOLOCK) WHERE MonLevel = @Lvl",
                new { Lvl = mobLvl }, cancellationToken: ct));
            if (rare is IDictionary<string, object> rdict)
            {
                double totalRare = 0;
                for (int i = 1; i <= 60; i++)
                {
                    if (rdict.TryGetValue($"ProbGroup{i}", out var v) && v is not null)
                        totalRare += Convert.ToDouble(v) * 100.0;
                }
                if (totalRare > 0)
                {
                    int deg = Math.Clamp((mobLvl + 9) / 10, 1, 14);
                    var sample = await conn.QueryFirstOrDefaultAsync<dynamic>(new CommandDefinition("""
                        SELECT TOP 1 rc.ID AS RefItemId, rc.CodeName128 AS ItemCode, rc.AssocFileIcon128 AS ItemIcon
                        FROM dbo._RefObjCommon rc WITH (NOLOCK)
                        INNER JOIN dbo._RefObjItem roi WITH (NOLOCK) ON roi.ID = rc.Link
                        WHERE rc.Service = 1 AND rc.TypeID1 = 3 AND rc.TypeID2 = 1 AND rc.TypeID3 = 6
                          AND rc.Rarity >= 2 AND (CAST(roi.ItemClass AS INT) + 2) / 3 = @Deg
                        ORDER BY rc.ID ASC
                        """, new { Deg = deg }, cancellationToken: ct));
                    if (sample is not null)
                    {
                        list.Add(new DropEntry(
                            mobId, mobCode, mobName, mobLvl, mobRarity,
                            (int)sample.RefItemId,
                            $"SOX_DEGREE_{deg:D2}",
                            $"{deg}DG Seal of Star / Moon / Sun Gear",
                            SroIconMapper.NormalizeItemIcon((string?)sample.ItemIcon),
                            1, 1, 0, 1,
                            Math.Round(totalRare, 4),
                            $"Lv.{mobLvl} Rare Drop Pool"));
                    }
                }
            }
        }

        return list;
    }

    private static (int MinLvl, int MaxLvl) GetElixirLevelBand(string codeName, int group)
    {
        if (codeName.EndsWith("_08", StringComparison.OrdinalIgnoreCase) || group == 8) return (65, 76);
        if (codeName.EndsWith("_09", StringComparison.OrdinalIgnoreCase) || group == 9) return (77, 87);
        if (codeName.EndsWith("_10", StringComparison.OrdinalIgnoreCase) || group == 10) return (88, 98);
        if (codeName.EndsWith("_11", StringComparison.OrdinalIgnoreCase) || group == 11) return (99, 110);
        return (1, 64);
    }

    private static string FormatDropSource(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Drop";
        if (raw is "Direct Drop" or "Custom Drop" || raw.Contains("World Drop") || raw.Contains("Alchemy Drop") || raw.Contains("Rare Drop"))
            return raw;
        return raw
            .Replace("VEYRA_", "", StringComparison.OrdinalIgnoreCase)
            .Replace("RIGID_", "", StringComparison.OrdinalIgnoreCase)
            .Replace("_DROPGROUP", "", StringComparison.OrdinalIgnoreCase)
            .Replace("_DROGROUP", "", StringComparison.OrdinalIgnoreCase)
            .Replace("_", " ")
            .Trim();
    }

    public async Task<IReadOnlyList<DropMobSummary>> GetDropMobsAsync(string? search, int limit = 100, CancellationToken ct = default)
    {
        var maxRows = Math.Clamp(limit, 1, 200);
        using var conn = _db.CreateShardConnection();

        if (string.IsNullOrWhiteSpace(search))
        {
            const string topSql = """
                ;WITH MobDrops AS (
                    SELECT d.RefMonsterID AS MobId, COUNT(1) AS Cnt
                    FROM dbo._RefMonster_AssignedItemDrop d WITH (NOLOCK)
                    GROUP BY d.RefMonsterID
                    UNION ALL
                    SELECT r.RefMonsterID AS MobId, COUNT(1) AS Cnt
                    FROM dbo._RefMonster_AssignedItemRndDrop r WITH (NOLOCK)
                    INNER JOIN dbo._RefDropItemGroup g WITH (NOLOCK) ON g.RefItemGroupID = r.RefItemGroupID AND g.Service = 1
                    WHERE r.Service = 1
                    GROUP BY r.RefMonsterID
                    UNION ALL
                    SELECT md.MonsterRefObjId AS MobId, COUNT(1) AS Cnt
                    FROM SILKROAD_R_VANGUARD.World.MonsterDrop md WITH (NOLOCK)
                    WHERE md.ShardId = @ShardId
                    GROUP BY md.MonsterRefObjId
                )
                SELECT TOP (@Limit)
                       rm.ID AS MonsterRefObjId,
                       rm.CodeName128 AS MobCode,
                       rm.NameStrID128 AS MobNameStr,
                       ISNULL(CAST(ch.Lvl AS INT), 0) AS MobLevel,
                       SUM(md.Cnt) AS DropCount
                FROM MobDrops md
                INNER JOIN dbo._RefObjCommon rm WITH (NOLOCK) ON rm.ID = md.MobId AND rm.Service = 1
                LEFT JOIN dbo._RefObjChar ch WITH (NOLOCK) ON ch.ID = rm.Link
                GROUP BY rm.ID, rm.CodeName128, rm.NameStrID128, ch.Lvl, rm.Rarity
                ORDER BY ISNULL(rm.Rarity, 0) DESC, ISNULL(ch.Lvl, 0) DESC, SUM(md.Cnt) DESC
                """;
            var topRows = await conn.QueryAsync<dynamic>(new CommandDefinition(topSql, new
            {
                ShardId = _shardId, Limit = maxRows
            }, cancellationToken: ct));

            return topRows.Select(r => new DropMobSummary(
                (int)r.MonsterRefObjId,
                (string)(r.MobCode ?? string.Empty),
                _loc.Resolve((string?)r.MobNameStr, (string?)r.MobCode),
                Convert.ToInt32(r.MobLevel ?? 0),
                Convert.ToInt32(r.DropCount ?? 0))).ToList();
        }

        var locKeys = _loc.SearchKeysByText(search, "SN_MOB_", 200).ToList();
        const string searchSql = """
            ;WITH MobDrops AS (
                SELECT MobId, SUM(Cnt) AS Cnt FROM (
                    SELECT d.RefMonsterID AS MobId, COUNT(1) AS Cnt
                    FROM dbo._RefMonster_AssignedItemDrop d WITH (NOLOCK)
                    GROUP BY d.RefMonsterID
                    UNION ALL
                    SELECT r.RefMonsterID AS MobId, COUNT(1) AS Cnt
                    FROM dbo._RefMonster_AssignedItemRndDrop r WITH (NOLOCK)
                    INNER JOIN dbo._RefDropItemGroup g WITH (NOLOCK) ON g.RefItemGroupID = r.RefItemGroupID AND g.Service = 1
                    WHERE r.Service = 1
                    GROUP BY r.RefMonsterID
                    UNION ALL
                    SELECT md.MonsterRefObjId AS MobId, COUNT(1) AS Cnt
                    FROM SILKROAD_R_VANGUARD.World.MonsterDrop md WITH (NOLOCK)
                    WHERE md.ShardId = @ShardId
                    GROUP BY md.MonsterRefObjId
                ) s GROUP BY MobId
            )
            SELECT TOP (@Limit)
                   rm.ID AS MonsterRefObjId,
                   rm.CodeName128 AS MobCode,
                   rm.NameStrID128 AS MobNameStr,
                   ISNULL(CAST(ch.Lvl AS INT), 0) AS MobLevel,
                   CASE WHEN ISNULL(md.Cnt, 0) > 0 THEN md.Cnt ELSE 4 END AS DropCount,
                   ISNULL(md.Cnt, 0) AS ExplicitCnt
            FROM dbo._RefObjCommon rm WITH (NOLOCK)
            LEFT JOIN dbo._RefObjChar ch WITH (NOLOCK) ON ch.ID = rm.Link
            LEFT JOIN MobDrops md ON md.MobId = rm.ID
            WHERE rm.Service = 1 AND rm.TypeID1 = 1 AND rm.TypeID2 = 2
              AND rm.CodeName128 NOT LIKE '%_CLON%' AND rm.CodeName128 NOT LIKE '%TEST%'
              AND (rm.CodeName128 LIKE @Search OR rm.NameStrID128 IN @Keys)
            ORDER BY CASE WHEN ISNULL(md.Cnt, 0) > 0 THEN 0 ELSE 1 END,
                     ISNULL(rm.Rarity, 0) DESC,
                     ISNULL(ch.Lvl, 0) DESC,
                     rm.ID ASC
            """;

        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(searchSql, new
        {
            ShardId = _shardId,
            Search = $"%{search.Trim()}%",
            Keys = locKeys.Count > 0 ? locKeys : ["__NO_MATCH__"],
            Limit = maxRows
        }, cancellationToken: ct));

        return rows.Select(r => new DropMobSummary(
            (int)r.MonsterRefObjId,
            (string)(r.MobCode ?? string.Empty),
            _loc.Resolve((string?)r.MobNameStr, (string?)r.MobCode),
            Convert.ToInt32(r.MobLevel ?? 0),
            Convert.ToInt32(r.DropCount ?? 0))).ToList();
    }

    public async Task<bool> AddItemToInventoryAsync(int charId, int refItemId, int quantity, byte optLevel, CancellationToken ct = default)
    {
        const string sql = """
            DECLARE @Slot TINYINT = (
                SELECT TOP 1 Slot FROM _Inventory WITH (NOLOCK)
                WHERE CharID = @CharId AND Slot >= 13 AND ItemID = 0
                ORDER BY Slot ASC
            );
            IF @Slot IS NULL BEGIN SELECT 0; RETURN; END

            DECLARE @Serial BIGINT = 0;
            INSERT INTO _Items (RefItemID, OptLevel, Variance, Data, CreaterName, MagParamNum,
                                MagParam1, MagParam2, MagParam3, MagParam4, MagParam5, MagParam6,
                                MagParam7, MagParam8, MagParam9, MagParam10, MagParam11, MagParam12, Serial64)
            VALUES (@RefItemId, @OptLevel, 0, @Quantity, 'VeyraGM', 0,
                    0,0,0,0,0,0,0,0,0,0,0,0, @Serial);

            DECLARE @NewId BIGINT = SCOPE_IDENTITY();
            UPDATE _Inventory SET ItemID = @NewId WHERE CharID = @CharId AND Slot = @Slot;
            SELECT 1;
            """;
        using var conn = _db.CreateShardConnection();
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new
        {
            CharId = charId, RefItemId = refItemId, Quantity = Math.Max(1, quantity), OptLevel = optLevel
        }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> DeleteItemFromPlayerAsync(int charId, long itemId64, string location, CancellationToken ct = default)
    {
        var loc = location?.Trim().ToLowerInvariant() ?? "inventory";
        var sql = loc switch
        {
            "avatar" => "UPDATE _InventoryForAvatar SET ItemID = 0 WHERE CharID = @CharId AND ItemID = @ItemId64",
            "chest" => """
                DECLARE @UserJid INT = ISNULL((SELECT TOP 1 UserJID FROM _User WITH (NOLOCK) WHERE CharID = @CharId), 0);
                UPDATE _Chest SET ItemID = 0 WHERE UserJID = @UserJid AND ItemID = @ItemId64;
                """,
            _ => "UPDATE _Inventory SET ItemID = 0 WHERE CharID = @CharId AND ItemID = @ItemId64"
        };

        using var conn = _db.CreateShardConnection();
        var affected = await conn.ExecuteAsync(new CommandDefinition(sql, new { CharId = charId, ItemId64 = itemId64 }, cancellationToken: ct));
        return affected > 0;
    }

    // Phase 2: Global Ctrl+K Command Palette Quick Search
    public async Task<QuickSearchResponse> QuickSearchAsync(string query, CancellationToken ct = default)
    {
        var likePattern = $"%{query}%";
        var locKeys = _loc.SearchKeysByText(query, "SN_ITEM_", 30).ToList();

        const string sql = $"""
            SELECT TOP 6
                   c.CharName16 AS CharName,
                   CAST(c.CurLevel AS INT) AS Level,
                   c.RefObjID AS RefObjId,
                   g.Name AS GuildName
            FROM _Char c WITH (NOLOCK)
            LEFT JOIN _Guild g WITH (NOLOCK) ON g.ID = c.GuildID AND g.ID > 0
            WHERE c.Deleted = 0 {NonGmCharFilter} AND c.CharName16 LIKE @Like
            ORDER BY c.CurLevel DESC, c.CharName16 ASC;

            SELECT TOP 4
                   g.Name,
                   CAST(g.Lvl AS INT) AS Level,
                   (SELECT COUNT(1) FROM _GuildMember gm WITH (NOLOCK) WHERE gm.GuildID = g.ID) AS MemberCount
            FROM _Guild g WITH (NOLOCK)
            WHERE g.ID > 0 {NonGmGuildFilter} AND g.Name LIKE @Like
            ORDER BY g.Lvl DESC, g.GatheredSP DESC;

            SELECT TOP 5
                   om.ItemID AS MarketId,
                   rc.CodeName128 AS CodeName,
                   rc.NameStrID128 AS NameStrId,
                   rc.AssocFileIcon128 AS IconPath,
                   om.Price,
                   ISNULL(i.OptLevel, 0) AS Plus,
                   om.ItemClass
            FROM _OpenMarket om WITH (NOLOCK)
            INNER JOIN _RefObjCommon rc WITH (NOLOCK) ON rc.ID = om.RefItemID
            LEFT JOIN _Items i WITH (NOLOCK) ON i.ID64 = om.ItemID
            WHERE om.Status = 1 AND om.EndDate > GETDATE()
              AND (rc.CodeName128 LIKE @Like OR rc.NameStrID128 IN @Keys)
            ORDER BY om.RegDate DESC;
            """;

        using var conn = _db.CreateShardConnection();
        using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            Like = likePattern,
            Keys = locKeys.Count > 0 ? locKeys : ["__NO_MATCH__"]
        }, cancellationToken: ct));

        var playersRaw = await multi.ReadAsync<dynamic>();
        var guildsRaw = await multi.ReadAsync<dynamic>();
        var itemsRaw = await multi.ReadAsync<dynamic>();

        var players = playersRaw.Select(p => new QuickSearchPlayer(
            CharName: (string)p.CharName,
            Level: (int)p.Level,
            RefObjId: (int)p.RefObjId,
            Race: SroIconMapper.GetRaceCode((int)p.RefObjId),
            GuildName: (string?)p.GuildName)).ToList();

        var guilds = guildsRaw.Select(g => new QuickSearchGuild(
            Name: (string)g.Name,
            Level: (int)g.Level,
            MemberCount: (int)g.MemberCount)).ToList();

        var items = itemsRaw.Select(it =>
        {
            var codeName = (string)it.CodeName;
            var itemClass = Convert.ToInt32(it.ItemClass);
            return new QuickSearchItem(
                MarketId: Convert.ToInt64(it.MarketId),
                Name: _loc.Resolve((string?)it.NameStrId, codeName),
                Icon: SroIconMapper.NormalizeItemIcon((string?)it.IconPath),
                Price: Convert.ToInt64(it.Price),
                Plus: Convert.ToInt32(it.Plus),
                SoxType: SroReferenceData.GetSoxType(codeName, itemClass));
        }).ToList();

        return new QuickSearchResponse(query, players, guilds, items);
    }
}
