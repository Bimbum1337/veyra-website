namespace Veyra.Web.Application.Common;

public sealed class VeyraOptions
{
    public const string SectionName = "Veyra";

    public short ShardId { get; set; } = 323;
    public string JwtSecret { get; set; } = string.Empty;
    public string JwtIssuer { get; set; } = "play-veyra.online";
    public string JwtAudience { get; set; } = "play-veyra.online";
    public int JwtExpiryHours { get; set; } = 24;
    public string FrontendUrl { get; set; } = "https://play-veyra.online";
    public string[] AllowedOrigins { get; set; } = ["https://play-veyra.online", "http://localhost:5173"];
    public string LocalizationPath { get; set; } = "Data/sro-localization.json";
    public bool RequireCaptcha { get; set; } = true;
    public bool TrustPostbackSourceIp { get; set; } = true;
}

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = false;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = "noreply@play-veyra.online";
    public string FromName { get; set; } = "Veyra Online";
    public bool Enabled { get; set; } = false;
}

public sealed record ApiResult<T>(bool Success, T? Data = default, string? Message = null, string? Error = null)
{
    public static ApiResult<T> Ok(T data, string? message = null) => new(true, data, message, null);
    public static ApiResult<T> Fail(string error) => new(false, default, null, error);
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
}

// Auth DTOs
public sealed record CaptchaChallenge(string Token, string ImageBase64);
public sealed record LoginRequest(string Username, string Password, string? CaptchaToken = null, string? CaptchaCode = null);
public sealed record LoginResponse(string Token, DateTime ExpiresAtUtc, UserSummary User);
public sealed record UserSummary(
    int Jid,
    string Username,
    string? Email,
    string Role,
    int SilkOwn,
    int SilkGift,
    int SilkPoint,
    int SilkOwnPremium,
    int VipLevel,
    DateTime? VipExpireDate,
    string? CountryCode,
    DateTime? RegDate);

public sealed record RegisterRequest(
    string Username,
    string Password,
    string Email,
    string? CountryCode = "US",
    string? CaptchaToken = null,
    string? CaptchaCode = null);

public sealed record VerifyEmailRequest(string Token);
public sealed record ForgotPasswordRequest(string Email, string? CaptchaToken = null, string? CaptchaCode = null);
public sealed record ResetPasswordRequest(string Token, string NewPassword);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record ChangeEmailRequest(string CurrentPassword, string NewEmail);

// Donation DTOs
public sealed record DonationInitRequest(string ProviderCode, string PackageId, string? EpinCode = null, string? EpinPassword = null);
public sealed record DonationInitResult(
    Guid OrderId,
    string ProviderCode,
    string Status,
    string? RedirectUrl,
    string? Message,
    int? SilkCredited = null);

public sealed record PaymentCallbackResult(bool Success, string? OrderId, string? ExternalId, decimal? AmountPaid, string? Message);

// Vote DTOs
public sealed record VoteSubmitRequest(string SiteCode);

// Reseller DTOs
public sealed record ResellerAddSilkRequest(string CharName, int Amount, string? Note = null);

// Admin CRUD DTOs
public sealed record NewsUpsertRequest(int? NewsId, string Title, string? Summary, string Content, string Category, string? ImageUrl, DateTime? PublishedAtUtc);
public sealed record DownloadUpsertRequest(int? LinkId, string Title, string Url, string? Tags, long SizeBytes, string? Description, string? ImageUrl);
public sealed record SettingUpsertRequest(string Key, string Value);
public sealed record RankingTabUpsertRequest(int? TabId, string Code, string Title, string IconKey, int SortOrder, bool IsEnabled);
public sealed record CmsPageUpsertRequest(int? PageId, string Slug, string Title, string Content, bool IsActive);
public sealed record StreamUpsertRequest(int? StreamId, string Platform, string Channel, string DisplayName, string? AvatarUrl);
public sealed record DonateProviderUpsertRequest(string ProviderCode, string DisplayName, bool IsEnabled, int SortOrder, string ConfigJson, string PackagesJson);
public sealed record AdminAddItemRequest(int CharId, int RefItemId, int Quantity = 1, byte OptLevel = 0, string? Note = null);
public sealed record AdminDeleteItemRequest(int CharId, long ItemId64, string Location = "inventory");

// Raw DB Row for Item Decoding (parameterless ctor for Dapper coercion + positional ctor for tests)
public sealed record RawItemRow
{
    public RawItemRow() { }

    public RawItemRow(
        int Slot, long ItemId64, int RefItemId, byte OptLevel, long Variance, int Data, int Advance,
        long MagParam1, long MagParam2, long MagParam3, long MagParam4, long MagParam5, long MagParam6,
        long MagParam7, long MagParam8, long MagParam9, long MagParam10, long MagParam11, long MagParam12,
        string CodeName128, string NameStrID128, string AssocFileIcon128,
        int TypeID1, int TypeID2, int TypeID3, int TypeID4,
        int Country, int Rarity, int ReqLevel1, int ReqLevelType2, int ReqLevel2,
        int MaxStack, int ReqGender, int ItemClass,
        float Dur_L, float Dur_U, float PD_L, float PD_U, float PDInc,
        float ER_L, float ER_U, float ERInc, float PAR_L, float PAR_U, float PARInc, float BR_L, float BR_U,
        float MD_L, float MD_U, float MDInc, float MAR_L, float MAR_U, float MARInc,
        float PDStr_L, float PDStr_U, float MDInt_L, float MDInt_U,
        float PAttackMin_L, float PAttackMin_U, float PAttackMax_L, float PAttackMax_U, float PAttackInc,
        float MAttackMin_L, float MAttackMin_U, float MAttackMax_L, float MAttackMax_U, float MAttackInc,
        float PAStrMin_L, float PAStrMin_U, float PAStrMax_L, float PAStrMax_U,
        float MAInt_Min_L, float MAInt_Min_U, float MAInt_Max_L, float MAInt_Max_U,
        float HR_L, float HR_U, float HRInc, float CHR_L, float CHR_U)
    {
        this.Slot = Slot; this.ItemId64 = ItemId64; this.RefItemId = RefItemId;
        this.OptLevel = OptLevel; this.Variance = Variance; this.Data = Data; this.Advance = Advance;
        this.MagParam1 = MagParam1; this.MagParam2 = MagParam2; this.MagParam3 = MagParam3;
        this.MagParam4 = MagParam4; this.MagParam5 = MagParam5; this.MagParam6 = MagParam6;
        this.MagParam7 = MagParam7; this.MagParam8 = MagParam8; this.MagParam9 = MagParam9;
        this.MagParam10 = MagParam10; this.MagParam11 = MagParam11; this.MagParam12 = MagParam12;
        this.CodeName128 = CodeName128; this.NameStrID128 = NameStrID128; this.AssocFileIcon128 = AssocFileIcon128;
        this.TypeID1 = TypeID1; this.TypeID2 = TypeID2; this.TypeID3 = TypeID3; this.TypeID4 = TypeID4;
        this.Country = Country; this.Rarity = Rarity; this.ReqLevel1 = ReqLevel1;
        this.ReqLevelType2 = ReqLevelType2; this.ReqLevel2 = ReqLevel2;
        this.MaxStack = MaxStack; this.ReqGender = ReqGender; this.ItemClass = ItemClass;
        this.Dur_L = Dur_L; this.Dur_U = Dur_U; this.PD_L = PD_L; this.PD_U = PD_U; this.PDInc = PDInc;
        this.ER_L = ER_L; this.ER_U = ER_U; this.ERInc = ERInc;
        this.PAR_L = PAR_L; this.PAR_U = PAR_U; this.PARInc = PARInc; this.BR_L = BR_L; this.BR_U = BR_U;
        this.MD_L = MD_L; this.MD_U = MD_U; this.MDInc = MDInc;
        this.MAR_L = MAR_L; this.MAR_U = MAR_U; this.MARInc = MARInc;
        this.PDStr_L = PDStr_L; this.PDStr_U = PDStr_U; this.MDInt_L = MDInt_L; this.MDInt_U = MDInt_U;
        this.PAttackMin_L = PAttackMin_L; this.PAttackMin_U = PAttackMin_U;
        this.PAttackMax_L = PAttackMax_L; this.PAttackMax_U = PAttackMax_U; this.PAttackInc = PAttackInc;
        this.MAttackMin_L = MAttackMin_L; this.MAttackMin_U = MAttackMin_U;
        this.MAttackMax_L = MAttackMax_L; this.MAttackMax_U = MAttackMax_U; this.MAttackInc = MAttackInc;
        this.PAStrMin_L = PAStrMin_L; this.PAStrMin_U = PAStrMin_U;
        this.PAStrMax_L = PAStrMax_L; this.PAStrMax_U = PAStrMax_U;
        this.MAInt_Min_L = MAInt_Min_L; this.MAInt_Min_U = MAInt_Min_U;
        this.MAInt_Max_L = MAInt_Max_L; this.MAInt_Max_U = MAInt_Max_U;
        this.HR_L = HR_L; this.HR_U = HR_U; this.HRInc = HRInc; this.CHR_L = CHR_L; this.CHR_U = CHR_U;
    }

    public int Slot { get; set; }
    public long ItemId64 { get; set; }
    public int RefItemId { get; set; }
    public byte OptLevel { get; set; }
    public long Variance { get; set; }
    public int Data { get; set; }
    public int Advance { get; set; }
    public long MagParam1 { get; set; }
    public long MagParam2 { get; set; }
    public long MagParam3 { get; set; }
    public long MagParam4 { get; set; }
    public long MagParam5 { get; set; }
    public long MagParam6 { get; set; }
    public long MagParam7 { get; set; }
    public long MagParam8 { get; set; }
    public long MagParam9 { get; set; }
    public long MagParam10 { get; set; }
    public long MagParam11 { get; set; }
    public long MagParam12 { get; set; }
    public string CodeName128 { get; set; } = string.Empty;
    public string NameStrID128 { get; set; } = string.Empty;
    public string AssocFileIcon128 { get; set; } = string.Empty;
    public int TypeID1 { get; set; }
    public int TypeID2 { get; set; }
    public int TypeID3 { get; set; }
    public int TypeID4 { get; set; }
    public int Country { get; set; }
    public int Rarity { get; set; }
    public int ReqLevel1 { get; set; }
    public int ReqLevelType2 { get; set; }
    public int ReqLevel2 { get; set; }
    public int MaxStack { get; set; }
    public int ReqGender { get; set; }
    public int ItemClass { get; set; }
    public float Dur_L { get; set; }
    public float Dur_U { get; set; }
    public float PD_L { get; set; }
    public float PD_U { get; set; }
    public float PDInc { get; set; }
    public float ER_L { get; set; }
    public float ER_U { get; set; }
    public float ERInc { get; set; }
    public float PAR_L { get; set; }
    public float PAR_U { get; set; }
    public float PARInc { get; set; }
    public float BR_L { get; set; }
    public float BR_U { get; set; }
    public float MD_L { get; set; }
    public float MD_U { get; set; }
    public float MDInc { get; set; }
    public float MAR_L { get; set; }
    public float MAR_U { get; set; }
    public float MARInc { get; set; }
    public float PDStr_L { get; set; }
    public float PDStr_U { get; set; }
    public float MDInt_L { get; set; }
    public float MDInt_U { get; set; }
    public float PAttackMin_L { get; set; }
    public float PAttackMin_U { get; set; }
    public float PAttackMax_L { get; set; }
    public float PAttackMax_U { get; set; }
    public float PAttackInc { get; set; }
    public float MAttackMin_L { get; set; }
    public float MAttackMin_U { get; set; }
    public float MAttackMax_L { get; set; }
    public float MAttackMax_U { get; set; }
    public float MAttackInc { get; set; }
    public float PAStrMin_L { get; set; }
    public float PAStrMin_U { get; set; }
    public float PAStrMax_L { get; set; }
    public float PAStrMax_U { get; set; }
    public float MAInt_Min_L { get; set; }
    public float MAInt_Min_U { get; set; }
    public float MAInt_Max_L { get; set; }
    public float MAInt_Max_U { get; set; }
    public float HR_L { get; set; }
    public float HR_U { get; set; }
    public float HRInc { get; set; }
    public float CHR_L { get; set; }
    public float CHR_U { get; set; }
}

// Raw DB row for _Schedule
public sealed record RawShardScheduleRow(
    int ScheduleIdx,
    int ScheduleDefineIdx,
    byte MainInterval_Type,
    byte? SubInterval_DayOfWeek,
    byte? SubInterval_StartTimeHour,
    byte? SubInterval_StartTimeMinute,
    byte? SubInterval_StartTimeSecond,
    int? SubInterval_DurationSecond,
    string? Description);

// Raw DB row for Config.Schedule + Event.Definition
public sealed record RawVanguardScheduleRow(
    int ScheduleId,
    string FeatureCode,
    string Name,
    string Cron,
    string TimeZone,
    int DurationSeconds,
    bool IsEnabled,
    string? EventDescription);
