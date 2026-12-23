namespace Veyra.Web.Domain.Models;

public sealed record DecodedBlueStat(string Desc, bool IsNegative, int SortKey);

public sealed record DecodedItemStats(
    string ItemType,
    string Degree,
    int DegreeNumber,
    string Race,
    string Gender,
    string SoxType,
    string SoxName,
    int ReqLevel,
    int Advance,
    string MountingPart,
    string MasteryLevel,
    string TimeEnd,
    int Amount,
    int ItemPoints,
    string? PhyAttack,
    string? MagAttack,
    string? PhyDefense,
    string? MagDefense,
    string? Durability,
    string? Parry,
    string? Hit,
    string? Critical,
    string? Block,
    string? PhyReinforce,
    string? MagReinforce,
    string? PhyAbsorption,
    string? MagAbsorption,
    IReadOnlyList<DecodedBlueStat> Blues);

public sealed record EquipmentItem(
    int Slot,
    long ItemId64,
    int RefItemId,
    string CodeName,
    string Name,
    string IconUrl,
    int OptLevel,
    int Advance,
    long Variance,
    int Data,
    int Rarity,
    int ItemClass,
    string SoxType,
    string SoxName,
    int ItemPoints,
    DecodedItemStats Stats);

public sealed record CharacterMastery(int MasteryId, string Name, string IconUrl, int Level);

public sealed record CharacterProfile(
    int CharId,
    string CharName,
    int RefObjId,
    string Race,
    string RaceIcon,
    string AvatarIcon,
    int Level,
    int MaxLevel,
    long ExpOffset,
    int Strength,
    int Intellect,
    int Hp,
    int Mp,
    long RemainGold,
    int RemainSkillPoint,
    int DailyPk,
    int TotalPk,
    int GuildId,
    string? GuildName,
    string? GuildCrestBase64,
    int JobType,
    string JobName,
    string JobIcon,
    int JobLevel,
    int HonorPoints,
    int HonorRank,
    string HonorIcon,
    int VipLevel,
    string VipIcon,
    int ItemPoints,
    int UniqueKills,
    int PvpKills,
    int PvpDeaths,
    int JobKills,
    bool IsOnline,
    int LatestRegion,
    DateTime? LastLogout,
    IReadOnlyList<CharacterMastery> Masteries,
    IReadOnlyList<EquipmentItem> Equipment,
    IReadOnlyList<EquipmentItem> Avatars,
    IReadOnlyList<EquipmentItem> JobEquipment);

public sealed record GuildMemberSummary(
    int CharId,
    string CharName,
    int CharLevel,
    int RefObjId,
    string Race,
    int MemberClass,
    long GpDonation,
    int Contribution,
    int GuildWarKill,
    int GuildWarKilled,
    DateTime? JoinDate,
    bool IsOnline);

public sealed record GuildDetail(
    int GuildId,
    string Name,
    int Level,
    long GatheredSp,
    DateTime? FoundationDate,
    int AllianceId,
    string? MasterCommentTitle,
    string? MasterComment,
    long Gold,
    string? CrestBase64,
    string? FortressName,
    int TotalItemPoints,
    int MemberCount,
    IReadOnlyList<GuildMemberSummary> Members,
    IReadOnlyList<UnionMemberGuild> Allies);

public sealed record UnionMemberGuild(
    int GuildId,
    string Name,
    int Level,
    int MemberCount,
    long GatheredSp,
    string? CrestBase64);

public sealed record UnionDetail(
    int UnionId,
    DateTime? FoundationDate,
    string? CrestBase64,
    int TotalMembers,
    long TotalSp,
    IReadOnlyList<UnionMemberGuild> Guilds);

public sealed record RankingEntry(
    int Rank,
    int EntityId,
    string Name,
    string? SecondaryName,
    string? Race,
    string? RaceIcon,
    string? AvatarIcon,
    string? JobIcon,
    string? GuildCrestBase64,
    int Level,
    long Score,
    long SecondaryScore,
    string? Extra,
    bool IsOnline);

public sealed record RankingTab(
    int TabId,
    string Code,
    string Title,
    string IconKey,
    int SortOrder,
    bool IsEnabled);

public sealed record ConsignmentListing(
    long ItemId,
    int RefItemId,
    string SellerName,
    string CodeName,
    string Name,
    string IconUrl,
    int OptLevel,
    int Advance,
    int Quantity,
    long Price,
    int ItemClass,
    string Degree,
    string SoxType,
    DateTime RegDate,
    DateTime EndDate,
    DecodedItemStats? Stats);

public sealed record DropEntry(
    int MonsterRefObjId,
    string MonsterCodeName,
    string MonsterName,
    int MonsterLevel,
    int MonsterRarity,
    int RefItemId,
    string ItemCodeName,
    string ItemName,
    string ItemIconUrl,
    int MinQuantity,
    int MaxQuantity,
    int MinDropCount,
    int MaxDropCount,
    double? DropChancePercent = null,
    string? DropSource = null);

public sealed record EventScheduleItem(
    int Id,
    string Name,
    string Source,
    DateTime StartUtc,
    DateTime EndUtc,
    int DurationSeconds,
    bool IsActive,
    string? Description);

public sealed record TournamentBracketMatch(
    int MatchId,
    int TournamentId,
    string BracketClass,
    int Round,
    int MatchPosition,
    bool IsBye,
    string? TeamALeader,
    string? TeamBLeader,
    string? WinnerLeader,
    string MatchStatus,
    int DrawAttempt,
    DateTime? StartedAt,
    DateTime? EndedAt);

public sealed record TournamentSummary(
    int TournamentId,
    int MatchSize,
    string StatusLabel,
    int IntBracketSize,
    int StrBracketSize,
    int CurrentRoundInt,
    int CurrentRoundStr,
    int ActivePlayers,
    int RunningMatches,
    DateTime? StartedAt,
    DateTime? CreatedAt);

public sealed record TournamentSnapshot(
    TournamentSummary? ActiveTournament,
    IReadOnlyList<TournamentBracketMatch> Bracket,
    IReadOnlyList<TournamentLeaderboardRow> Leaderboard,
    IReadOnlyList<TournamentHistoryRow> History);

public sealed record TournamentLeaderboardRow(
    int CharId,
    string CharName,
    int TotalMatches,
    int TotalKills,
    int TotalDeaths,
    int MatchWins,
    int BestPlacement);

public sealed record TournamentHistoryRow(
    int TournamentId,
    int MatchSize,
    string Status,
    int IntBracketSize,
    int StrBracketSize,
    DateTime? StartedAt,
    DateTime? EndedAt,
    int? DurationMinutes,
    int TotalMatches,
    int TotalPlayers,
    string? IntChampion,
    string? StrChampion);

public sealed record KillLogEntry(
    long KillId,
    DateTime AtUtc,
    byte KillKind,
    int KillerCharId,
    string KillerName,
    int? KilledCharId,
    string? KilledName,
    int? RefObjId,
    string? TargetName,
    short WorldId,
    short RegionId);

public sealed record SoxDropEntry(
    long DropId,
    DateTime AtUtc,
    int CharId,
    string CharName,
    int RefItemId,
    string ItemName,
    string ItemCodeName,
    string ItemIconUrl,
    string SoxType,
    int MonsterRefObjId,
    string MonsterName,
    short RegionId);

public sealed record GlobalChatEntry(
    long MessageId,
    DateTime AtUtc,
    int CharId,
    string CharName,
    string Message);

public sealed record AccountUser(
    int Jid,
    int PortalJid,
    string Username,
    string? Email,
    string PasswordHash,
    int Active,
    string? CountryCode,
    string? UserIp,
    byte SecPrimary,
    byte SecContent,
    byte SecGrade,
    DateTime? RegDate,
    DateTime? VisitDate,
    int SilkOwn,
    int SilkGift,
    int SilkPoint,
    int SilkOwnPremium,
    int VipLevel,
    DateTime? VipExpireDate,
    string Role);

public sealed record NewsArticle(
    int NewsId,
    string Title,
    string? Summary,
    string Content,
    string Category,
    string? ImageUrl,
    DateTime PublishedAtUtc,
    DateTime ChangedAtUtc);

public sealed record DownloadMirror(
    int LinkId,
    string Title,
    string Url,
    string? Tags,
    long SizeBytes,
    string? Description,
    string? ImageUrl,
    DateTime CreatedAtUtc,
    DateTime ChangedAtUtc);

public sealed record CmsPage(
    int PageId,
    string Slug,
    string Title,
    string Content,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime ChangedAtUtc);

public sealed record StreamerInfo(
    int StreamId,
    string Platform,
    string Channel,
    string DisplayName,
    string? AvatarUrl,
    DateTime CreatedAtUtc,
    DateTime ChangedAtUtc);

public sealed record DonatePackage(
    string Id,
    string Name,
    decimal AmountUsd,
    int Silk,
    int Bonus);

public sealed record DonateProvider(
    string ProviderCode,
    string DisplayName,
    bool IsEnabled,
    int SortOrder,
    string ConfigJson,
    string PackagesJson,
    DateTime UpdatedAtUtc);

public sealed record DonateOrder(
    Guid OrderId,
    int UserJid,
    string ProviderCode,
    string? ExternalId,
    string PackageId,
    decimal AmountUsd,
    int SilkAmount,
    int BonusSilk,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record VoteSiteStatus(
    string SiteCode,
    string Name,
    string VoteUrl,
    string PostbackParameter,
    int RewardSilk,
    int CooldownHours,
    bool IsEnabled,
    bool CanVote,
    DateTime? NextVoteAtUtc);

public sealed record ResellerTransferLog(
    long LogId,
    int ResellerJid,
    string? ResellerUsername,
    int TargetJid,
    string TargetCharName,
    int SilkAmount,
    string? Note,
    DateTime CreatedAtUtc);

public sealed record AdminPlayerSummary(
    int CharId,
    string CharName,
    int UserJid,
    string? Username,
    int Level,
    int RefObjId,
    string Race,
    string? GuildName,
    long Gold,
    int SilkOwn,
    bool IsOnline,
    DateTime? LastLogout);

public sealed record AdminPlayerInspection(
    CharacterProfile Profile,
    int UserJid,
    string? Username,
    string? Email,
    int SilkOwn,
    int SilkGift,
    int SilkPoint,
    int SilkOwnPremium,
    long StorageGold,
    IReadOnlyList<EquipmentItem> Inventory,
    IReadOnlyList<EquipmentItem> Chest,
    IReadOnlyList<PetSummary> Pets);

public sealed record PetSummary(
    int CosId,
    string? CharName,
    int Level,
    int RefCharId,
    string CodeName,
    string DisplayName,
    int State,
    int ItemCount);

public sealed record MapPlayerLocation(
    int CharId,
    string CharName,
    int Level,
    int RefObjId,
    string Race,
    int JobType,
    short RegionId,
    float PosX,
    float PosY,
    float PosZ,
    short WorldId);

public sealed record AdminItemSearchResult(
    int RefItemId,
    string CodeName,
    string Name,
    string IconUrl,
    int ReqLevel,
    int ItemClass,
    int MaxStack,
    int TypeId1,
    int TypeId2,
    int TypeId3,
    int TypeId4,
    int Rarity);

// Phase 2 expansion models
public sealed record UniqueBoardEntry(
    int RefObjId,
    string CodeName,
    string Name,
    int Level,
    string PortraitUrl,
    string? LastKiller,
    DateTime? LastKillAtUtc,
    long TotalKills);

public sealed record UniqueHunterRank(
    int Rank,
    int CharId,
    string CharName,
    long Kills,
    DateTime? LastKillAtUtc);

public sealed record UniqueBoardResponse(
    IReadOnlyList<UniqueBoardEntry> Uniques,
    IReadOnlyList<UniqueHunterRank> TopHunters);

public sealed record AlchemyPlusRate(
    int Plus,
    decimal BaseChancePercent,
    decimal LuckyPowderBonusPercent,
    decimal TotalWithPowderPercent);

public sealed record AlchemyStoneNote(
    string Name,
    string Effect,
    string Recommendation);

public sealed record AlchemyFeatureNote(
    string Name,
    string Description);

public sealed record AlchemyRatesResponse(
    string Source,
    IReadOnlyList<AlchemyPlusRate> Rates,
    IReadOnlyList<AlchemyStoneNote> Stones,
    IReadOnlyList<AlchemyFeatureNote> SpecialSystems);

public sealed record CharacterCompareWinners(
    string ItemPoints,
    string Level,
    string GearPlus,
    string Hp,
    string Mp,
    string PvpKills,
    string UniqueKills);

public sealed record CharacterCompareMetrics(
    int ItemPointsDelta,
    double AvgPlusDelta,
    int WeaponPlusDelta,
    int LevelDelta,
    int HpDelta,
    int MpDelta,
    int StrDelta,
    int IntDelta,
    int PvpKillsDelta,
    int JobKillsDelta,
    int UniqueKillsDelta,
    CharacterCompareWinners Winners);

public sealed record CharacterCompareResponse(
    CharacterProfile Left,
    CharacterProfile Right,
    CharacterCompareMetrics Comparison);

public sealed record QuickSearchPlayer(
    string CharName,
    int Level,
    int RefObjId,
    string Race,
    string? GuildName);

public sealed record QuickSearchGuild(
    string Name,
    int Level,
    int MemberCount);

public sealed record QuickSearchItem(
    long MarketId,
    string Name,
    string Icon,
    long Price,
    int Plus,
    string SoxType);

public sealed record QuickSearchResponse(
    string Query,
    IReadOnlyList<QuickSearchPlayer> Players,
    IReadOnlyList<QuickSearchGuild> Guilds,
    IReadOnlyList<QuickSearchItem> Items);
