using Veyra.Web.Domain.Enums;
using Xunit;

namespace Veyra.Web.Tests;

public class RankingKindTests
{
    [Theory]
    [InlineData("itempoints", RankingKind.ItemPoints)]
    [InlineData("level", RankingKind.Level)]
    [InlineData("guild", RankingKind.Guild)]
    [InlineData("union", RankingKind.Union)]
    [InlineData("honor", RankingKind.Honor)]
    [InlineData("job", RankingKind.Job)]
    [InlineData("job_hunter", RankingKind.JobHunter)]
    [InlineData("job_thief", RankingKind.JobThief)]
    [InlineData("unique", RankingKind.Unique)]
    [InlineData("pvp", RankingKind.Pvp)]
    [InlineData("job_kills", RankingKind.JobKills)]
    [InlineData("survival", RankingKind.Survival)]
    public void ParsesAll12WhitelistedCodes(string code, RankingKind expected)
    {
        Assert.True(RankingKindExtensions.TryParseCode(code, out var actual));
        Assert.Equal(expected, actual);
        Assert.Equal(code, actual.ToCode());
    }

    [Theory]
    [InlineData("'; DROP TABLE _Char; --")]
    [InlineData("unknown_tab")]
    [InlineData("")]
    [InlineData(null)]
    public void RejectsNonWhitelistedOrInjectionInputs(string? input)
    {
        Assert.False(RankingKindExtensions.TryParseCode(input, out _));
    }
}
