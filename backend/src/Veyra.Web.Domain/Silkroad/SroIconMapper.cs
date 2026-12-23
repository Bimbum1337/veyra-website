namespace Veyra.Web.Domain.Silkroad;

/// <summary>
/// Normalizes Silkroad Online asset paths into consistent web paths under /assets/images/sro/.
/// </summary>
public static class SroIconMapper
{
    public const string IconPrefix = "/assets/images/sro/";

    public static string NormalizeItemIcon(string? assocFileIcon)
    {
        if (string.IsNullOrWhiteSpace(assocFileIcon))
            return "/assets/images/slot.png";

        var path = assocFileIcon.Trim().Replace('\\', '/').ToLowerInvariant();
        if (path.StartsWith('/')) path = path[1..];
        if (path.StartsWith("icon/", StringComparison.Ordinal)) path = path["icon/".Length..];

        if (path.EndsWith(".ddj", StringComparison.Ordinal))
            path = path[..^4] + ".png";
        else if (!path.EndsWith(".png", StringComparison.Ordinal) &&
                 !path.EndsWith(".jpg", StringComparison.Ordinal) &&
                 !path.EndsWith(".webp", StringComparison.Ordinal))
            path += ".png";

        return IconPrefix + path;
    }

    public static string NormalizeMasteryIcon(int masteryId) => masteryId switch
    {
        257 => $"{IconPrefix}skillmastery/china/mastery_sword.png",
        258 => $"{IconPrefix}skillmastery/china/mastery_spear.png",
        259 => $"{IconPrefix}skillmastery/china/mastery_bow.png",
        273 => $"{IconPrefix}skillmastery/china/mastery_cold.png",
        274 => $"{IconPrefix}skillmastery/china/mastery_lightning.png",
        275 => $"{IconPrefix}skillmastery/china/mastery_fire.png",
        276 => $"{IconPrefix}skillmastery/china/mastery_water.png",
        513 => $"{IconPrefix}skillmastery/europe/eu_warrior.png",
        514 => $"{IconPrefix}skillmastery/europe/eu_wizard.png",
        515 => $"{IconPrefix}skillmastery/europe/eu_rog.png",
        516 => $"{IconPrefix}skillmastery/europe/eu_warlock.png",
        517 => $"{IconPrefix}skillmastery/europe/eu_bard.png",
        518 => $"{IconPrefix}skillmastery/europe/eu_cleric.png",
        _ => $"{IconPrefix}skillmastery/skl_mastery_disable.png"
    };

    public static string GetRaceIcon(int refObjId) =>
        refObjId >= 14000 ? "/assets/images/com_kindred_europe.png" : "/assets/images/com_kindred_china.png";

    public static string GetRaceCode(int refObjId) =>
        refObjId >= 14000 ? "EU" : "CH";

    public static string GetCharacterAvatarIcon(int refObjId) =>
        $"/assets/images/chars/{refObjId}.png";

    public static string GetJobIcon(int jobType) => jobType switch
    {
        1 => "/assets/images/com_job_merchant.png",
        2 => "/assets/images/com_job_thief.png",
        3 => "/assets/images/com_job_hunter.png",
        _ => string.Empty
    };

    public static string GetJobName(int jobType) => jobType switch
    {
        1 => "Trader",
        2 => "Thief",
        3 => "Hunter",
        _ => "None"
    };

    public static string GetHonorBadgeIcon(int rank) => rank switch
    {
        1 => "/assets/images/com_honor_level_1.png",
        <= 5 => "/assets/images/com_honor_level_2.png",
        <= 15 => "/assets/images/com_honor_level_3.png",
        <= 50 => "/assets/images/com_honor_level_4.png",
        <= 100 => "/assets/images/com_honor_level_5.png",
        _ => string.Empty
    };

    public static string GetVipBadgeIcon(int vipLevel) =>
        vipLevel is >= 1 and <= 6 ? $"/assets/images/viplevel_{vipLevel}.jpg" : string.Empty;

    public static string GetFortressIcon(int fortressId) => fortressId switch
    {
        1 => "/assets/images/fw_bg.png",
        3 => "/assets/images/fw_bg.png",
        4 => "/assets/images/fw_bg.png",
        6 => "/assets/images/fw_bg.png",
        _ => "/assets/images/fw_bg.png"
    };

    private const string UniqueArtVersion = "?v=sro3";

    public static string GetUniquePortraitUrl(string? codeName)
    {
        var c = codeName?.Trim().ToUpperInvariant() ?? string.Empty;
        if (c.Contains("TIGER")) return $"/assets/images/uniques/MOB_CH_TIGERWOMAN.png{UniqueArtVersion}";
        if (c.Contains("KERB") || c.Contains("CERB")) return $"/assets/images/uniques/MOB_EU_KERBEROS.png{UniqueArtVersion}";
        if (c.Contains("IVY")) return $"/assets/images/uniques/MOB_AM_IVY.png{UniqueArtVersion}";
        if (c.Contains("URUCHI")) return $"/assets/images/uniques/MOB_OA_URUCHI.png{UniqueArtVersion}";
        if (c.Contains("ISY")) return $"/assets/images/uniques/MOB_KK_ISYUTARU.png{UniqueArtVersion}";
        if (c.Contains("BONELORD") || c.Contains("YARKAN") || c.Contains("LORD")) return $"/assets/images/uniques/MOB_TK_BONELORD.png{UniqueArtVersion}";
        if (c.Contains("TAHOMET") || c.Contains("SHAITAN") || c.Contains("DEMON") || c.Contains("SHY")) return $"/assets/images/uniques/MOB_RM_TAHOMET.png{UniqueArtVersion}";
        if (c.Contains("WHITESNAKE") || c.Contains("MEDUSA") || c.Contains("SNAKE")) return $"/assets/images/uniques/MOB_TQ_WHITESNAKE.png{UniqueArtVersion}";
        if (c.Contains("MUSTAFA") || c.Contains("MERIKH")) return $"/assets/images/uniques/MOB_ARABIA_MUSTAFA.png{UniqueArtVersion}";
        if (c.Contains("KARKADANN")) return $"/assets/images/uniques/MOB_ARABIA_KARKADANN.png{UniqueArtVersion}";
        if (c.Contains("KHULOOD")) return $"/assets/images/uniques/MOB_ARABIA_KHULOOD.png{UniqueArtVersion}";
        if (c.Contains("ROC")) return $"/assets/images/uniques/MOB_RM_ROC.png{UniqueArtVersion}";
        return $"/assets/images/uniques/MOB_RM_ROC.png{UniqueArtVersion}";
    }
}
