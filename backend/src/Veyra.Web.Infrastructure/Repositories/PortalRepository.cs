using Dapper;
using Veyra.Web.Application.Interfaces;

namespace Veyra.Web.Infrastructure.Repositories;

public sealed class PortalRepository : IPortalRepository
{
    private readonly ISqlConnectionFactory _db;

    public PortalRepository(ISqlConnectionFactory db) => _db = db;

    public async Task UpdatePasswordAsync(int portalJid, string newPasswordMd5, CancellationToken ct = default)
    {
        const string sql = "UPDATE MU_User SET UserPwd = @Password WHERE JID = @PortalJid";
        using var conn = _db.CreatePortalConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { PortalJid = portalJid, Password = newPasswordMd5 }, cancellationToken: ct));
    }

    public async Task UpdateEmailAsync(int portalJid, string newEmail, CancellationToken ct = default)
    {
        const string sql = """
            IF EXISTS (SELECT 1 FROM MU_Email WHERE JID = @PortalJid)
                UPDATE MU_Email SET EmailAddr = @Email WHERE JID = @PortalJid;
            ELSE
                INSERT INTO MU_Email (JID, EmailAddr) VALUES (@PortalJid, @Email);
            """;
        using var conn = _db.CreatePortalConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { PortalJid = portalJid, Email = newEmail }, cancellationToken: ct));
    }

    public async Task<string?> GetEmailAsync(int portalJid, CancellationToken ct = default)
    {
        const string sql = "SELECT EmailAddr FROM MU_Email WITH (NOLOCK) WHERE JID = @PortalJid";
        using var conn = _db.CreatePortalConnection();
        return await conn.QueryFirstOrDefaultAsync<string?>(new CommandDefinition(sql, new { PortalJid = portalJid }, cancellationToken: ct));
    }

    public async Task LogSilkChangeAsync(int portalJid, int changedSilk, int remainedSilk, byte silkType = 3, byte sellingTypeId = 2, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO APH_ChangedSilk
                (InvoiceID, PTInvoiceID, ManagerGiftID, JID, RemainedSilk, ChangedSilk, SilkType, SellingTypeID, ChangeDate, AvailableDate, AvailableStatus)
            VALUES
                (NULL, NULL, NULL, @PortalJid, @RemainedSilk, @ChangedSilk, @SilkType, @SellingTypeId, GETUTCDATE(), DATEADD(YEAR, 10, GETUTCDATE()), 'Y')
            """;
        using var conn = _db.CreatePortalConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            PortalJid = portalJid,
            RemainedSilk = remainedSilk,
            ChangedSilk = changedSilk,
            SilkType = silkType,
            SellingTypeId = sellingTypeId
        }, cancellationToken: ct));
    }

    public async Task<(int VipLevel, DateTime? ExpireDate)> GetVipInfoAsync(int portalJid, CancellationToken ct = default)
    {
        const string sql = "SELECT CAST(VIPLv AS INT) AS VipLv, ExpireDate FROM MU_VIP_Info WITH (NOLOCK) WHERE JID = @PortalJid";
        using var conn = _db.CreatePortalConnection();
        var row = await conn.QueryFirstOrDefaultAsync<dynamic>(
            new CommandDefinition(sql, new { PortalJid = portalJid }, cancellationToken: ct));
        if (row is null) return (0, null);
        int vipLv = Convert.ToInt32(row.VipLv ?? 0);
        DateTime? expireDate = row.ExpireDate is DateTime dt ? dt : null;
        return (vipLv, expireDate);
    }
}
