namespace Veyra.Web.Domain.Enums;

/// <summary>
/// Strictly whitelisted ranking categories. Zero dynamic raw SQL is ever derived from user input.
/// </summary>
public enum RankingKind
{
    ItemPoints,
    Level,
    Guild,
    Union,
    Honor,
    Job,
    JobHunter,
    JobThief,
    Unique,
    Pvp,
    JobKills,
    Survival
}

public static class RankingKindExtensions
{
    public static bool TryParseCode(string? raw, out RankingKind kind)
    {
        switch (raw?.Trim().ToLowerInvariant())
        {
            case "itempoints":
            case "item_points":
            case "player":
                kind = RankingKind.ItemPoints;
                return true;
            case "level":
                kind = RankingKind.Level;
                return true;
            case "guild":
            case "guilds":
                kind = RankingKind.Guild;
                return true;
            case "union":
            case "unions":
                kind = RankingKind.Union;
                return true;
            case "honor":
                kind = RankingKind.Honor;
                return true;
            case "job":
            case "job_trader":
                kind = RankingKind.Job;
                return true;
            case "job_hunter":
            case "hunter":
                kind = RankingKind.JobHunter;
                return true;
            case "job_thief":
            case "thief":
                kind = RankingKind.JobThief;
                return true;
            case "unique":
            case "uniques":
                kind = RankingKind.Unique;
                return true;
            case "pvp":
                kind = RankingKind.Pvp;
                return true;
            case "job_kills":
            case "jobkills":
                kind = RankingKind.JobKills;
                return true;
            case "survival":
                kind = RankingKind.Survival;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    public static string ToCode(this RankingKind kind) => kind switch
    {
        RankingKind.ItemPoints => "itempoints",
        RankingKind.Level => "level",
        RankingKind.Guild => "guild",
        RankingKind.Union => "union",
        RankingKind.Honor => "honor",
        RankingKind.Job => "job",
        RankingKind.JobHunter => "job_hunter",
        RankingKind.JobThief => "job_thief",
        RankingKind.Unique => "unique",
        RankingKind.Pvp => "pvp",
        RankingKind.JobKills => "job_kills",
        RankingKind.Survival => "survival",
        _ => "itempoints"
    };
}
