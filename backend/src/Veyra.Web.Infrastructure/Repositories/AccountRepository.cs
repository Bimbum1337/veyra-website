using System.Data;
using Dapper;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Infrastructure.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly ISqlConnectionFactory _db;

    public AccountRepository(ISqlConnectionFactory db) => _db = db;

    public async Task<AccountUser?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.JID, u.PortalJID, u.StrUserID, u.password, u.Active, u.CountryCode, u.UserIP,
                   u.sec_primary, u.sec_content, u.sec_grade, u.RegDate, u.VisitDate,
                   ISNULL(s.silk_own, 0) AS SilkOwn,
                   ISNULL(s.silk_gift, 0) AS SilkGift,
                   ISNULL(s.silk_point, 0) AS SilkPoint,
                   ISNULL(s.silk_own_premium, 0) AS SilkOwnPremium,
                   e.EmailAddr AS Email,
                   ISNULL(v.VIPLv, 0) AS VipLevel,
                   v.ExpireDate AS VipExpireDate
            FROM TB_User u WITH (NOLOCK)
            LEFT JOIN SK_Silk s WITH (NOLOCK) ON s.JID = u.JID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_Email e WITH (NOLOCK) ON e.JID = u.PortalJID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_VIP_Info v WITH (NOLOCK) ON v.JID = u.PortalJID
            WHERE u.StrUserID = @Username
            """;

        using var conn = _db.CreateAccountConnection();
        var row = await conn.QueryFirstOrDefaultAsync<DbAccountRow>(
            new CommandDefinition(sql, new { Username = username }, cancellationToken: ct));
        return row is null ? null : Map(row);
    }

    public async Task<AccountUser?> GetByJidAsync(int jid, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.JID, u.PortalJID, u.StrUserID, u.password, u.Active, u.CountryCode, u.UserIP,
                   u.sec_primary, u.sec_content, u.sec_grade, u.RegDate, u.VisitDate,
                   ISNULL(s.silk_own, 0) AS SilkOwn,
                   ISNULL(s.silk_gift, 0) AS SilkGift,
                   ISNULL(s.silk_point, 0) AS SilkPoint,
                   ISNULL(s.silk_own_premium, 0) AS SilkOwnPremium,
                   e.EmailAddr AS Email,
                   ISNULL(v.VIPLv, 0) AS VipLevel,
                   v.ExpireDate AS VipExpireDate
            FROM TB_User u WITH (NOLOCK)
            LEFT JOIN SK_Silk s WITH (NOLOCK) ON s.JID = u.JID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_Email e WITH (NOLOCK) ON e.JID = u.PortalJID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_VIP_Info v WITH (NOLOCK) ON v.JID = u.PortalJID
            WHERE u.JID = @Jid
            """;

        using var conn = _db.CreateAccountConnection();
        var row = await conn.QueryFirstOrDefaultAsync<DbAccountRow>(
            new CommandDefinition(sql, new { Jid = jid }, cancellationToken: ct));
        return row is null ? null : Map(row);
    }

    public async Task<AccountUser?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.JID, u.PortalJID, u.StrUserID, u.password, u.Active, u.CountryCode, u.UserIP,
                   u.sec_primary, u.sec_content, u.sec_grade, u.RegDate, u.VisitDate,
                   ISNULL(s.silk_own, 0) AS SilkOwn,
                   ISNULL(s.silk_gift, 0) AS SilkGift,
                   ISNULL(s.silk_point, 0) AS SilkPoint,
                   ISNULL(s.silk_own_premium, 0) AS SilkOwnPremium,
                   e.EmailAddr AS Email,
                   ISNULL(v.VIPLv, 0) AS VipLevel,
                   v.ExpireDate AS VipExpireDate
            FROM GB_JoymaxPortal.dbo.MU_Email e WITH (NOLOCK)
            INNER JOIN TB_User u WITH (NOLOCK) ON u.PortalJID = e.JID
            LEFT JOIN SK_Silk s WITH (NOLOCK) ON s.JID = u.JID
            LEFT JOIN GB_JoymaxPortal.dbo.MU_VIP_Info v WITH (NOLOCK) ON v.JID = u.PortalJID
            WHERE e.EmailAddr = @Email
            """;

        using var conn = _db.CreateAccountConnection();
        var row = await conn.QueryFirstOrDefaultAsync<DbAccountRow>(
            new CommandDefinition(sql, new { Email = email }, cancellationToken: ct));
        return row is null ? null : Map(row);
    }

    public async Task<int> RegisterUserAsync(
        string username,
        string passwordMd5,
        string email,
        string countryCode,
        string ipAddress,
        CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@szUserID", username, DbType.AnsiString, size: 128);
        p.Add("@szPassword", passwordMd5, DbType.AnsiString, size: 32);
        p.Add("@szEmail", email, DbType.AnsiString, size: 255);
        p.Add("@szCountry", countryCode, DbType.AnsiString, size: 2);
        p.Add("@szRegistrantIP", ipAddress, DbType.AnsiString, size: 15);

        using var conn = _db.CreateAccountConnection();
        var code = await conn.ExecuteScalarAsync<int?>(
            new CommandDefinition("_Rigid_Register_User", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return code ?? 0;
    }

    public async Task UpdatePasswordAsync(int jid, string newPasswordMd5, CancellationToken ct = default)
    {
        const string sql = "UPDATE TB_User SET [password] = @Password WHERE JID = @Jid";
        using var conn = _db.CreateAccountConnection();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { Jid = jid, Password = newPasswordMd5 }, cancellationToken: ct));
    }

    public async Task<int> AddSilkAsync(int jid, int silkOwnDelta, int silkGiftDelta = 0, byte reason = 1, CancellationToken ct = default)
    {
        const string sql = """
            IF EXISTS (SELECT 1 FROM SK_Silk WHERE JID = @Jid)
                UPDATE SK_Silk
                SET silk_own = silk_own + @SilkOwnDelta,
                    silk_gift = silk_gift + @SilkGiftDelta
                WHERE JID = @Jid;
            ELSE
                INSERT INTO SK_Silk (JID, silk_own, silk_gift, silk_point, silk_own_premium, silk_gift_premium)
                VALUES (@Jid, @SilkOwnDelta, @SilkGiftDelta, 0, 0, 0);

            DECLARE @Remain INT = (SELECT silk_own FROM SK_Silk WHERE JID = @Jid);

            INSERT INTO SK_SilkChange_BY_Web (JID, silk_remain, silk_offset, silk_type, reason)
            VALUES (@Jid, @Remain, @SilkOwnDelta, 0, @Reason);

            SELECT @Remain;
            """;

        using var conn = _db.CreateAccountConnection();
        return await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { Jid = jid, SilkOwnDelta = silkOwnDelta, SilkGiftDelta = silkGiftDelta, Reason = reason }, cancellationToken: ct));
    }

    public async Task<int> GetOnlineCountAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT ISNULL((
                SELECT TOP 1 CAST(nUserCount AS INT)
                FROM dbo._ShardCurrentUser WITH (NOLOCK)
                ORDER BY nID DESC
            ), 0)
            """;
        using var conn = _db.CreateAccountConnection();
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, cancellationToken: ct));
    }

    public async Task<int> GetTotalAccountsAsync(CancellationToken ct = default)
    {
        using var conn = _db.CreateAccountConnection();
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(1) FROM TB_User WITH (NOLOCK) WHERE sec_primary = 3 AND sec_content = 3", cancellationToken: ct));
    }

    private static AccountUser Map(DbAccountRow r) => new(
        Jid: r.JID,
        PortalJid: r.PortalJID,
        Username: r.StrUserID,
        Email: r.Email,
        PasswordHash: r.Password ?? string.Empty,
        Active: r.Active,
        CountryCode: r.CountryCode,
        UserIp: r.UserIP,
        SecPrimary: r.sec_primary,
        SecContent: r.sec_content,
        SecGrade: r.sec_grade,
        RegDate: r.RegDate,
        VisitDate: r.VisitDate,
        SilkOwn: r.SilkOwn,
        SilkGift: r.SilkGift,
        SilkPoint: r.SilkPoint,
        SilkOwnPremium: r.SilkOwnPremium,
        VipLevel: r.VipLevel,
        VipExpireDate: r.VipExpireDate,
        Role: SecurityHelpers.DetermineRole(r.sec_primary, r.sec_content));

    private sealed class DbAccountRow
    {
        public int JID { get; set; }
        public int PortalJID { get; set; }
        public string StrUserID { get; set; } = string.Empty;
        public string? Password { get; set; }
        public int Active { get; set; }
        public string? CountryCode { get; set; }
        public string? UserIP { get; set; }
        public byte sec_primary { get; set; }
        public byte sec_content { get; set; }
        public byte sec_grade { get; set; }
        public DateTime? RegDate { get; set; }
        public DateTime? VisitDate { get; set; }
        public int SilkOwn { get; set; }
        public int SilkGift { get; set; }
        public int SilkPoint { get; set; }
        public int SilkOwnPremium { get; set; }
        public string? Email { get; set; }
        public int VipLevel { get; set; }
        public DateTime? VipExpireDate { get; set; }
    }
}
