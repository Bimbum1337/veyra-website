using System.Data;
using Veyra.Web.Application.Common;
using Veyra.Web.Domain.Enums;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Interfaces;

public interface ISqlConnectionFactory
{
    IDbConnection CreateAccountConnection();
    IDbConnection CreatePortalConnection();
    IDbConnection CreateShardConnection();
    IDbConnection CreateShardLogConnection();
    IDbConnection CreateVanguardConnection();
    IDbConnection CreateEventsConnection();
}

public interface ISroLocalizationProvider
{
    string Resolve(string? key, string? fallback = null);
    IReadOnlyList<string> SearchKeysByText(string query, string? keyPrefix = null, int limit = 50);
    int Count { get; }
}

public interface IEmailSender
{
    Task<bool> SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc, string Jti) CreateToken(int jid, string username, string role);
    void RevokeToken(string jti, DateTime expiresAtUtc);
    bool IsRevoked(string jti);
}

public interface ICaptchaService
{
    CaptchaChallenge Generate();
    bool ValidateAndConsume(string? token, string? code);
}

public interface IAccountRepository
{
    Task<AccountUser?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<AccountUser?> GetByJidAsync(int jid, CancellationToken ct = default);
    Task<AccountUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<int> RegisterUserAsync(string username, string passwordMd5, string email, string countryCode, string ipAddress, CancellationToken ct = default);
    Task UpdatePasswordAsync(int jid, string newPasswordMd5, CancellationToken ct = default);
    Task<int> AddSilkAsync(int jid, int silkOwnDelta, int silkGiftDelta = 0, byte reason = 1, CancellationToken ct = default);
    Task<int> GetOnlineCountAsync(CancellationToken ct = default);
    Task<int> GetTotalAccountsAsync(CancellationToken ct = default);
}

public interface IPortalRepository
{
    Task UpdatePasswordAsync(int portalJid, string newPasswordMd5, CancellationToken ct = default);
    Task UpdateEmailAsync(int portalJid, string newEmail, CancellationToken ct = default);
    Task<string?> GetEmailAsync(int portalJid, CancellationToken ct = default);
    Task LogSilkChangeAsync(int portalJid, int changedSilk, int remainedSilk, byte silkType = 3, byte sellingTypeId = 2, CancellationToken ct = default);
    Task<(int VipLevel, DateTime? ExpireDate)> GetVipInfoAsync(int portalJid, CancellationToken ct = default);
}

public interface IShardRepository
{
    Task<int> GetOnlinePlayerCountAsync(CancellationToken ct = default);
    Task<int> GetTotalCharacterCountAsync(CancellationToken ct = default);
    Task<int> GetTotalGuildCountAsync(CancellationToken ct = default);
    Task<PagedResult<RankingEntry>> GetRankingsAsync(RankingKind kind, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<CharacterProfile?> GetCharacterProfileAsync(string charName, CancellationToken ct = default);
    Task<GuildDetail?> GetGuildDetailAsync(string guildName, CancellationToken ct = default);
    Task<UnionDetail?> GetUnionDetailAsync(int unionId, CancellationToken ct = default);
    Task<IReadOnlyList<CharacterSummaryRow>> GetCharactersByUserJidAsync(int userJid, CancellationToken ct = default);
    Task<CharacterBasicRow?> FindCharacterByNameAsync(string charName, CancellationToken ct = default);
    Task<IReadOnlyList<CharacterBasicRow>> SearchCharactersAsync(string query, int limit = 20, CancellationToken ct = default);
    Task<PagedResult<ConsignmentListing>> GetConsignmentListingsAsync(string? search, int? degree, string? itemType, string? sort, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<RawShardScheduleRow>> GetSchedulesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MapPlayerLocation>> GetOnlineMapPlayersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<FortressOwnershipRow>> GetFortressOwnershipAsync(CancellationToken ct = default);
    Task<PagedResult<AdminPlayerSummary>> SearchAdminPlayersAsync(string? query, int page, int pageSize, CancellationToken ct = default);
    Task<AdminPlayerInspection?> GetAdminPlayerInspectionAsync(int charId, CancellationToken ct = default);
    Task<IReadOnlyList<EquipmentItem>> GetPetInventoryAsync(int cosId, CancellationToken ct = default);
    Task<IReadOnlyList<AdminItemSearchResult>> SearchRefItemsAsync(string query, int limit = 50, CancellationToken ct = default);
    Task<IReadOnlyList<DropEntry>> SearchDropsByRefItemIdsAsync(IReadOnlyList<int> refItemIds, int? monsterRefObjId, int limit = 100, CancellationToken ct = default);
    Task<IReadOnlyList<DropMobSummary>> GetDropMobsAsync(string? search, int limit = 100, CancellationToken ct = default);
    Task<bool> AddItemToInventoryAsync(int charId, int refItemId, int quantity, byte optLevel, CancellationToken ct = default);
    Task<bool> DeleteItemFromPlayerAsync(int charId, long itemId64, string location, CancellationToken ct = default);
    Task<QuickSearchResponse> QuickSearchAsync(string query, CancellationToken ct = default);
}

public interface IShardLogRepository
{
    Task<IReadOnlyList<KillLogEntry>> GetRecentCharLogsAsync(int charId, int limit = 50, CancellationToken ct = default);
}

public interface IVanguardRepository
{
    Task<IReadOnlyDictionary<string, string>> GetSettingsAsync(CancellationToken ct = default);
    Task UpsertSettingAsync(string key, string value, CancellationToken ct = default);

    Task<IReadOnlyList<RankingTab>> GetRankingTabsAsync(bool enabledOnly = true, CancellationToken ct = default);
    Task<int> UpsertRankingTabAsync(RankingTabUpsertRequest req, CancellationToken ct = default);
    Task DeleteRankingTabAsync(int tabId, CancellationToken ct = default);

    Task<PagedResult<NewsArticle>> GetNewsAsync(string? category, int page, int pageSize, CancellationToken ct = default);
    Task<NewsArticle?> GetNewsByIdAsync(int newsId, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetNewsCategoriesAsync(CancellationToken ct = default);
    Task<int> UpsertNewsAsync(NewsUpsertRequest req, CancellationToken ct = default);
    Task DeleteNewsAsync(int newsId, CancellationToken ct = default);

    Task<IReadOnlyList<DownloadMirror>> GetDownloadsAsync(CancellationToken ct = default);
    Task<int> UpsertDownloadAsync(DownloadUpsertRequest req, CancellationToken ct = default);
    Task DeleteDownloadAsync(int linkId, CancellationToken ct = default);

    Task<IReadOnlyList<CmsPage>> GetPagesAsync(bool activeOnly = true, CancellationToken ct = default);
    Task<CmsPage?> GetPageBySlugAsync(string slug, CancellationToken ct = default);
    Task<int> UpsertPageAsync(CmsPageUpsertRequest req, CancellationToken ct = default);
    Task DeletePageAsync(int pageId, CancellationToken ct = default);

    Task<IReadOnlyList<StreamerInfo>> GetStreamsAsync(CancellationToken ct = default);
    Task<int> UpsertStreamAsync(StreamUpsertRequest req, CancellationToken ct = default);
    Task DeleteStreamAsync(int streamId, CancellationToken ct = default);

    Task<IReadOnlyList<RawVanguardScheduleRow>> GetSchedulesAsync(CancellationToken ct = default);

    Task<PagedResult<KillLogEntry>> GetKillLogsAsync(byte killKind, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<SoxDropEntry>> GetSoxDropsAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<GlobalChatEntry>> GetGlobalChatsAsync(string? search, int page, int pageSize, CancellationToken ct = default);

    Task<IReadOnlyList<VoteSiteStatus>> GetVoteSitesForUserAsync(int? userJid, CancellationToken ct = default);
    Task<VoteSiteRow?> GetVoteSiteByCodeAsync(string siteCode, CancellationToken ct = default);
    Task<bool> IsVotePostbackSourceAllowedAsync(string siteCode, string ipAddress, CancellationToken ct = default);
    Task<DateTime?> GetLastVoteNextAtAsync(int userJid, string siteCode, CancellationToken ct = default);
    Task RecordVoteAsync(int userJid, string siteCode, byte[] addressHash, int cooldownHours, Guid? transferId, CancellationToken ct = default);

    Task<IReadOnlyList<DonateProvider>> GetDonateProvidersAsync(bool enabledOnly = true, CancellationToken ct = default);
    Task<DonateProvider?> GetDonateProviderByCodeAsync(string providerCode, CancellationToken ct = default);
    Task UpsertDonateProviderAsync(DonateProviderUpsertRequest req, CancellationToken ct = default);
    Task CreateDonateOrderAsync(DonateOrder order, CancellationToken ct = default);
    Task<DonateOrder?> GetDonateOrderByIdAsync(Guid orderId, CancellationToken ct = default);
    Task<IReadOnlyList<DonateOrder>> GetDonateOrdersByUserAsync(int userJid, int limit = 50, CancellationToken ct = default);
    Task<PagedResult<DonateOrder>> GetAllDonateOrdersAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<bool> TryCompleteDonateOrderAsync(Guid orderId, string? externalId, CancellationToken ct = default);
    Task UpdateDonateOrderStatusAsync(Guid orderId, string status, string? externalId, CancellationToken ct = default);

    Task RecordEconomyLedgerAsync(int userJid, int? charId, byte currencyKind, long delta, long? balanceBefore, long? balanceAfter, short reasonCode, string featureCode, long refId, string? performedBy, CancellationToken ct = default);

    Task RecordResellerTransferAsync(int resellerJid, int targetJid, string targetCharName, int silkAmount, string? note, CancellationToken ct = default);
    Task<PagedResult<ResellerTransferLog>> GetResellerLogsAsync(int? resellerJid, int page, int pageSize, CancellationToken ct = default);

    Task StoreAccountTokenAsync(int userJid, byte tokenKind, byte[] tokenHash, TimeSpan lifetime, CancellationToken ct = default);
    Task<int?> ConsumeAccountTokenAsync(byte tokenKind, byte[] tokenHash, CancellationToken ct = default);

    Task<FinancialStatsRow> GetFinancialStatsAsync(CancellationToken ct = default);
    Task<UniqueBoardResponse> GetUniqueBoardAsync(CancellationToken ct = default);
    Task<(IReadOnlyList<RawAlchemyElixirRateRow> ElixirRates, IReadOnlyList<RawAlchemyPowderRateRow> PowderRates)> GetRawAlchemyRatesAsync(CancellationToken ct = default);
}

public interface ITournamentRepository
{
    Task<TournamentSnapshot> GetActiveSnapshotAsync(CancellationToken ct = default);
    Task<TournamentSnapshot> GetTournamentDetailAsync(int tournamentId, CancellationToken ct = default);
    Task<IReadOnlyList<TournamentLeaderboardRow>> GetLeaderboardAsync(int limit = 50, CancellationToken ct = default);
    Task<IReadOnlyList<TournamentHistoryRow>> GetHistoryAsync(int limit = 30, CancellationToken ct = default);
}

public interface IPaymentGatewayFactory
{
    Task<DonationInitResult> InitiateAsync(DonateProvider provider, DonateOrder order, DonatePackage package, string callbackUrl, string returnUrl, DonationInitRequest req, CancellationToken ct = default);
    Task<PaymentCallbackResult> VerifyCallbackAsync(DonateProvider provider, DonateOrder? order, IDictionary<string, string> queryOrForm, string rawBody, IDictionary<string, string> headers, CancellationToken ct = default);
}

// Lightweight helper records shared between interfaces and repositories
public sealed record CharacterSummaryRow(int CharId, string CharName, int Level, int RefObjId, string Race, string AvatarIcon, long Gold, int GuildId, string? GuildName, bool IsOnline);
public sealed record CharacterBasicRow(int CharId, int UserJid, string CharName, int Level, int RefObjId);
public sealed record FortressOwnershipRow(int FortressId, string FortressName, string IconUrl, int GuildId, string? GuildName, int TaxRatio, long Tax, int OccupyCount);
public sealed record DropMobSummary(int MonsterRefObjId, string MonsterCodeName, string MonsterName, int MonsterLevel, int DropCount);
public sealed record VoteSiteRow(string SiteCode, string Name, string VoteUrl, string PostbackParameter, int RewardSilk, int CooldownHours, bool IsEnabled);
public sealed record FinancialStatsRow(decimal TotalRevenueUsd, int CompletedOrders, int PendingOrders, long TotalSilkSold, long TotalBonusSilk, long TotalResellerSilk, int TotalVotes);
public sealed record RawAlchemyElixirRateRow(string ElixirCodeName, byte Plus, int SuccessRate);
public sealed record RawAlchemyPowderRateRow(string PowderCodeName, byte Plus, int SuccessRate);
