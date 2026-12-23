using Dapper;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Infrastructure.Repositories;

public sealed class ShardLogRepository : IShardLogRepository
{
    private readonly ISqlConnectionFactory _db;
    private readonly ISroLocalizationProvider _loc;
    private readonly short _shardId;

    public ShardLogRepository(ISqlConnectionFactory db, ISroLocalizationProvider loc, IOptions<VeyraOptions> options)
    {
        _db = db;
        _loc = loc;
        _shardId = options.Value.ShardId;
    }

    public async Task<IReadOnlyList<KillLogEntry>> GetRecentCharLogsAsync(int charId, int limit = 50, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP (@Limit)
                   k.KillId, k.AtUtc, k.KillKind,
                   k.KillerCharId, ISNULL(kc.CharName16, '') AS KillerName,
                   k.KilledCharId, vc.CharName16 AS KilledName,
                   k.RefObjId, ro.NameStrID128 AS TargetNameStr, ro.CodeName128 AS TargetCodeName,
                   k.WorldId, k.RegionId
            FROM Log.KillLog k WITH (NOLOCK)
            LEFT JOIN SILKROAD_R_SHARD.dbo._Char kc WITH (NOLOCK) ON kc.CharID = k.KillerCharId
            LEFT JOIN SILKROAD_R_SHARD.dbo._Char vc WITH (NOLOCK) ON vc.CharID = k.KilledCharId
            LEFT JOIN SILKROAD_R_SHARD.dbo._RefObjCommon ro WITH (NOLOCK) ON ro.ID = k.RefObjId
            WHERE k.ShardId = @ShardId AND (k.KillerCharId = @CharId OR k.KilledCharId = @CharId)
            ORDER BY k.AtUtc DESC
            """;

        using var conn = _db.CreateVanguardConnection();
        var rows = await conn.QueryAsync<dynamic>(new CommandDefinition(sql, new { ShardId = _shardId, CharId = charId, Limit = Math.Clamp(limit, 1, 200) }, cancellationToken: ct));

        return rows.Select(r => new KillLogEntry(
            KillId: (long)r.KillId,
            AtUtc: (DateTime)r.AtUtc,
            KillKind: (byte)r.KillKind,
            KillerCharId: (int)r.KillerCharId,
            KillerName: (string)(r.KillerName ?? string.Empty),
            KilledCharId: (int?)r.KilledCharId,
            KilledName: (string?)r.KilledName,
            RefObjId: (int?)r.RefObjId,
            TargetName: r.TargetNameStr is string sn ? _loc.Resolve(sn, (string?)r.TargetCodeName) : (string?)r.KilledName,
            WorldId: (short)r.WorldId,
            RegionId: (short)r.RegionId)).ToList();
    }
}
