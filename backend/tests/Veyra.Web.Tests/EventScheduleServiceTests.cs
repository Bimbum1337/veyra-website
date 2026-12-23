using Veyra.Web.Application.Common;
using Veyra.Web.Application.Services;
using Xunit;

namespace Veyra.Web.Tests;

public class EventScheduleServiceTests
{
    [Fact]
    public void MergesShardDailyAndVanguardCronSchedules()
    {
        var now = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
        var shardRows = new[]
        {
            new RawShardScheduleRow(1, 9, 1, null, 18, 0, 0, 3600, "Medusa"),
            new RawShardScheduleRow(2, 4, 3, 7, 20, 0, 0, 5400, "Fortress War"),
        };
        var vanguardRows = new[]
        {
            new RawVanguardScheduleRow(10, "Trivia", "Trivia every 30m", "*/30 * * * *", "UTC", 300, true, "Answer questions"),
            new RawVanguardScheduleRow(11, "Disabled", "Off", "0 * * * *", "UTC", 300, false, null),
            new RawVanguardScheduleRow(12, "BadCron", "Bad", "not a cron", "UTC", 300, true, null),
        };

        var merged = EventScheduleService.MergeSchedules(shardRows, vanguardRows, now);

        Assert.Equal(3, merged.Count);
        Assert.Contains(merged, e => e.Name == "Medusa" && e.Source == "shard");
        Assert.Contains(merged, e => e.Name == "Fortress War" && e.Source == "shard");
        Assert.Contains(merged, e => e.Name == "Trivia every 30m" && e.Source == "vanguard");
    }

    [Fact]
    public void MarksActiveShardEventCorrectly()
    {
        var now = new DateTime(2026, 12, 22, 18, 30, 0, DateTimeKind.Utc);
        var row = new RawShardScheduleRow(1, 9, 1, null, 18, 0, 0, 3600, "Medusa");

        var item = EventScheduleService.ComputeNextShardOccurrence(row, now);
        Assert.NotNull(item);
        Assert.True(item.IsActive);
        Assert.Equal(new DateTime(2026, 12, 22, 18, 0, 0, DateTimeKind.Utc), item.StartUtc);
    }
}
