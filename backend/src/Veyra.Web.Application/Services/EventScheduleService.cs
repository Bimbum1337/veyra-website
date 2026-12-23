using Cronos;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

/// <summary>
/// Merges Silkroad _Schedule (daily/weekly) with SILKROAD_R_VANGUARD Event.Definition / Config.Schedule (Cronos).
/// </summary>
public sealed class EventScheduleService
{
    private const string CacheKey = "veyra:event_schedule";

    public static readonly IReadOnlyDictionary<int, string> ShardEventNames = new Dictionary<int, string>
    {
        [2] = "Special Trade",
        [4] = "Fortress War",
        [7] = "Capture The Flag (CTF)",
        [9] = "Medusa",
        [10] = "Roc",
        [12] = "Selket & Neith",
        [13] = "Anubis & Isis",
        [14] = "Haroeris & Seth",
        [17] = "Battle Arena (Random)",
        [19] = "Battle Arena (Party)",
        [21] = "Battle Arena (Guild)",
        [23] = "Battle Arena (Job)",
        [49] = "Survival (Party)",
        [50] = "Survival (Solo)",
    };

    private readonly IShardRepository _shardRepo;
    private readonly IVanguardRepository _vanguardRepo;
    private readonly IMemoryCache _cache;
    private readonly ILogger<EventScheduleService> _logger;

    public EventScheduleService(
        IShardRepository shardRepo,
        IVanguardRepository vanguardRepo,
        IMemoryCache cache,
        ILogger<EventScheduleService> logger)
    {
        _shardRepo = shardRepo;
        _vanguardRepo = vanguardRepo;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<EventScheduleItem>> GetScheduleAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyList<EventScheduleItem>? cached) && cached is not null)
            return cached;

        var shardRows = await _shardRepo.GetSchedulesAsync(ct);
        var vanguardRows = await _vanguardRepo.GetSchedulesAsync(ct);

        var merged = MergeSchedules(shardRows, vanguardRows, DateTime.UtcNow, _logger);
        _cache.Set(CacheKey, merged, TimeSpan.FromMinutes(1));
        return merged;
    }

    public static IReadOnlyList<EventScheduleItem> MergeSchedules(
        IEnumerable<RawShardScheduleRow> shardRows,
        IEnumerable<RawVanguardScheduleRow> vanguardRows,
        DateTime nowUtc,
        ILogger? logger = null)
    {
        var results = new List<EventScheduleItem>();

        // 1. Shard _Schedule rows grouped by ScheduleDefineIdx (pick soonest or active occurrence)
        var shardGroups = shardRows
            .Where(s => ShardEventNames.ContainsKey(s.ScheduleDefineIdx))
            .GroupBy(s => s.ScheduleDefineIdx);

        foreach (var group in shardGroups)
        {
            EventScheduleItem? best = null;
            foreach (var row in group)
            {
                var computed = ComputeNextShardOccurrence(row, nowUtc);
                if (computed is null) continue;

                if (best is null || computed.IsActive || (!best.IsActive && computed.StartUtc < best.StartUtc))
                    best = computed;
            }

            if (best is not null)
                results.Add(best);
        }

        // 2. Vanguard Config.Schedule + Event.Definition using Cronos
        foreach (var vRow in vanguardRows)
        {
            if (!vRow.IsEnabled || string.IsNullOrWhiteSpace(vRow.Cron))
                continue;

            var item = ComputeNextVanguardOccurrence(vRow, nowUtc, logger);
            if (item is not null)
                results.Add(item);
        }

        return results
            .OrderByDescending(e => e.IsActive)
            .ThenBy(e => e.StartUtc)
            .ToList();
    }

    public static EventScheduleItem? ComputeNextShardOccurrence(RawShardScheduleRow row, DateTime nowUtc)
    {
        try
        {
            var durationSec = Math.Max(0, row.SubInterval_DurationSecond ?? 0);
            int hour = row.SubInterval_StartTimeHour ?? 0;
            int minute = row.SubInterval_StartTimeMinute ?? 0;
            int second = row.SubInterval_StartTimeSecond ?? 0;
            if (hour is < 0 or > 23 || minute is < 0 or > 59 || second is < 0 or > 59)
                return null;

            DateTime? start = null;

            // MainInterval_Type == 1: Daily
            if (row.MainInterval_Type == 1 && row.SubInterval_StartTimeHour.HasValue)
            {
                var todayStart = new DateTime(
                    nowUtc.Year, nowUtc.Month, nowUtc.Day,
                    hour, minute, second, DateTimeKind.Utc);

                var todayEnd = todayStart.AddSeconds(durationSec);
                start = nowUtc >= todayEnd ? todayStart.AddDays(1) : todayStart;
            }
            // MainInterval_Type == 3: Weekly (SRO: 1=Mon..6=Sat, 7=Sun)
            else if (row.MainInterval_Type == 3 && row.SubInterval_DayOfWeek.HasValue)
            {
                var dbDay = row.SubInterval_DayOfWeek.Value;
                var targetDay = dbDay == 7 ? DayOfWeek.Sunday : (DayOfWeek)(dbDay % 7);
                var daysUntil = ((int)targetDay - (int)nowUtc.DayOfWeek + 7) % 7;

                var candidate = nowUtc.Date.AddDays(daysUntil)
                    .AddHours(hour)
                    .AddMinutes(minute)
                    .AddSeconds(second);
                candidate = DateTime.SpecifyKind(candidate, DateTimeKind.Utc);

                if (daysUntil == 0 && nowUtc >= candidate.AddSeconds(durationSec))
                    candidate = candidate.AddDays(7);

                start = candidate;
            }

            if (!start.HasValue) return null;

            var end = start.Value.AddSeconds(durationSec);
            var isActive = durationSec > 0 && nowUtc >= start.Value && nowUtc <= end;
            var name = ShardEventNames.TryGetValue(row.ScheduleDefineIdx, out var mapped)
                ? mapped
                : (string.IsNullOrWhiteSpace(row.Description) ? $"Event #{row.ScheduleDefineIdx}" : row.Description);

            return new EventScheduleItem(
                Id: row.ScheduleDefineIdx,
                Name: name,
                Source: "shard",
                StartUtc: start.Value,
                EndUtc: end,
                DurationSeconds: durationSec,
                IsActive: isActive,
                Description: string.IsNullOrWhiteSpace(row.Description) ? null : row.Description);
        }
        catch
        {
            return null;
        }
    }

    public static EventScheduleItem? ComputeNextVanguardOccurrence(
        RawVanguardScheduleRow row,
        DateTime nowUtc,
        ILogger? logger = null)
    {
        try
        {
            var parts = row.Cron.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var format = parts.Length == 6 ? CronFormat.IncludeSeconds : CronFormat.Standard;
            var expr = CronExpression.Parse(row.Cron.Trim(), format);

            var tz = ResolveTimeZone(row.TimeZone);
            var next = expr.GetNextOccurrence(nowUtc.AddSeconds(-1), tz, inclusive: true);
            if (!next.HasValue) return null;

            var startUtc = DateTime.SpecifyKind(next.Value, DateTimeKind.Utc);
            var durationSec = row.DurationSeconds > 0 ? row.DurationSeconds : 600;
            var endUtc = startUtc.AddSeconds(durationSec);
            var isActive = nowUtc >= startUtc && nowUtc <= endUtc;

            return new EventScheduleItem(
                Id: -Math.Abs(row.ScheduleId),
                Name: string.IsNullOrWhiteSpace(row.Name) ? row.FeatureCode : row.Name,
                Source: "vanguard",
                StartUtc: startUtc,
                EndUtc: endUtc,
                DurationSeconds: durationSec,
                IsActive: isActive,
                Description: row.EventDescription);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Invalid cron expression '{Cron}' for schedule {ScheduleId} ({Name})",
                row.Cron, row.ScheduleId, row.Name);
            return null;
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string? tzName)
    {
        if (string.IsNullOrWhiteSpace(tzName) || tzName.Equals("UTC", StringComparison.OrdinalIgnoreCase))
            return TimeZoneInfo.Utc;
        if (tzName.Equals("Local", StringComparison.OrdinalIgnoreCase))
            return TimeZoneInfo.Utc; // Normalize server schedules to UTC for API consistency

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(tzName);
        }
        catch
        {
            return TimeZoneInfo.Utc;
        }
    }
}
