using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;
using Veyra.Web.Domain.Models;
using Veyra.Web.Domain.Silkroad;
using Xunit;

namespace Veyra.Web.Tests;

public class Phase2EndpointsTests
{
    private static CharacterProfile MakeProfile(
        int charId, string name, int level, int hp, int mp, int str, int intel,
        int itemPoints, int pvpKills, int jobKills, int uniqueKills,
        IReadOnlyList<EquipmentItem> equipment) => new(
        CharId: charId, CharName: name, RefObjId: 1907, Race: "CH",
        RaceIcon: "/assets/images/sro/badges/race_ch.png",
        AvatarIcon: "/assets/images/sro/chars/1907.png",
        Level: level, MaxLevel: 130, ExpOffset: 0,
        Strength: str, Intellect: intel, Hp: hp, Mp: mp,
        RemainGold: 0, RemainSkillPoint: 0, DailyPk: 0, TotalPk: 0,
        GuildId: 0, GuildName: null, GuildCrestBase64: null,
        JobType: 0, JobName: "None", JobIcon: "", JobLevel: 0,
        HonorPoints: 0, HonorRank: 0, HonorIcon: "", VipLevel: 0, VipIcon: "",
        ItemPoints: itemPoints, UniqueKills: uniqueKills, PvpKills: pvpKills,
        PvpDeaths: 0, JobKills: jobKills, IsOnline: false, LatestRegion: 0,
        LastLogout: null, Masteries: [], Equipment: equipment, Avatars: [], JobEquipment: []);

    private static EquipmentItem MakeEquip(int slot, int optLevel, int advance) => new(
        Slot: slot, ItemId64: slot + 1, RefItemId: 100 + slot, CodeName: "ITEM_TEST",
        Name: "Test Gear", IconUrl: "/assets/images/sro/item/etc/empty.png",
        OptLevel: optLevel, Advance: advance, Variance: 0, Data: 0, Rarity: 2,
        ItemClass: 33, SoxType: "Seal of Nova", SoxName: "Fight", ItemPoints: 100,
        Stats: new DecodedItemStats(
            "Weapon", "11 degrees", 11, "Chinese", "", "Seal of Nova", "Fight", 101, advance,
            "Weapon", "", "", 0, 100, null, null, null, null, null, null, null, null,
            null, null, null, null, null, []));

    [Fact]
    public void AlchemyRates_ReturnsDefaultFallbackWhenDbIsEmpty()
    {
        var resp = AlchemyRateService.BuildResponse([], []);

        Assert.Equal("default", resp.Source);
        Assert.Equal(15, resp.Rates.Count);
        Assert.Equal(1, resp.Rates[0].Plus);
        Assert.Equal(15, resp.Rates[^1].Plus);
        Assert.Contains(resp.Stones, s => s.Name.Contains("Immortal"));
        Assert.Contains(resp.Stones, s => s.Name.Contains("Astral"));
        Assert.Contains(resp.Stones, s => s.Name.Contains("Steady"));
        Assert.Contains(resp.Stones, s => s.Name.Contains("Lucky"));
        Assert.Contains(resp.Stones, s => s.Name.Contains("Proof"));
        Assert.Contains(resp.SpecialSystems, f => f.Name.Contains("Wheel of Fate"));
        Assert.Contains(resp.SpecialSystems, f => f.Name.Contains("Wheel of Fortune"));
        Assert.Contains(resp.SpecialSystems, f => f.Name.Contains("Feather Pen"));
    }

    [Fact]
    public void AlchemyRates_UsesDbSourceWhenRowsExist()
    {
        var elixirs = new[]
        {
            new RawAlchemyElixirRateRow("ELIXIR_WEAPON", 1, 100),
            new RawAlchemyElixirRateRow("ELIXIR_WEAPON", 5, 4250), // basis points -> 42.5%
        };
        var powders = new[]
        {
            new RawAlchemyPowderRateRow("POWDER_LUCK_11", 5, 10),
        };

        var resp = AlchemyRateService.BuildResponse(elixirs, powders);

        Assert.Equal("db", resp.Source);
        Assert.Equal(2, resp.Rates.Count);
        var plus5 = resp.Rates.Single(r => r.Plus == 5);
        Assert.Equal(42.5m, plus5.BaseChancePercent);
        Assert.Equal(10m, plus5.LuckyPowderBonusPercent);
        Assert.Equal(52.5m, plus5.TotalWithPowderPercent);
    }

    [Fact]
    public void Compare_CalculatesDeltasAndWinnersIncludingTies()
    {
        var left = MakeProfile(
            charId: 1, name: "Alpha", level: 130, hp: 50000, mp: 20000, str: 500, intel: 200,
            itemPoints: 1850, pvpKills: 45, jobKills: 12, uniqueKills: 10,
            equipment: [MakeEquip(6, optLevel: 10, advance: 2), MakeEquip(0, optLevel: 8, advance: 0)]);

        var right = MakeProfile(
            charId: 2, name: "Beta", level: 130, hp: 40000, mp: 30000, str: 200, intel: 550,
            itemPoints: 1600, pvpKills: 60, jobKills: 10, uniqueKills: 4,
            equipment: [MakeEquip(6, optLevel: 9, advance: 1), MakeEquip(0, optLevel: 7, advance: 1)]);

        var cmp = CharacterCompareService.ComputeComparison(left, right);

        Assert.Equal(250, cmp.ItemPointsDelta);
        Assert.Equal(1.0, cmp.AvgPlusDelta);
        Assert.Equal(2, cmp.WeaponPlusDelta);
        Assert.Equal(0, cmp.LevelDelta);
        Assert.Equal(10000, cmp.HpDelta);
        Assert.Equal(-10000, cmp.MpDelta);
        Assert.Equal(300, cmp.StrDelta);
        Assert.Equal(-350, cmp.IntDelta);
        Assert.Equal(-15, cmp.PvpKillsDelta);
        Assert.Equal(2, cmp.JobKillsDelta);
        Assert.Equal(6, cmp.UniqueKillsDelta);

        Assert.Equal("left", cmp.Winners.ItemPoints);
        Assert.Equal("tie", cmp.Winners.Level);
        Assert.Equal("left", cmp.Winners.GearPlus);
        Assert.Equal("left", cmp.Winners.Hp);
        Assert.Equal("right", cmp.Winners.Mp);
        Assert.Equal("right", cmp.Winners.PvpKills);
        Assert.Equal("left", cmp.Winners.UniqueKills);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("  Tiger  ", "Tiger")]
    public void QuickSearch_NormalizesWhitespace(string? raw, string expected)
    {
        Assert.Equal(expected, QuickSearchService.NormalizeQuery(raw));
    }

    [Fact]
    public void QuickSearch_ClampsToMax64Chars()
    {
        var oversized = new string('A', 120);
        var normalized = QuickSearchService.NormalizeQuery(oversized);
        Assert.Equal(64, normalized.Length);
    }

    [Fact]
    public void UniquePortraitMapper_MapsKnownAndFallbackUniques()
    {
        Assert.Equal("/assets/images/uniques/MOB_CH_TIGERWOMAN.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("MOB_CH_TIGERWOMAN"));
        Assert.Equal("/assets/images/uniques/MOB_TQ_WHITESNAKE.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("mob_tq_whitesnake"));
        Assert.Equal("/assets/images/uniques/MOB_ARABIA_MUSTAFA.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("MOB_ARABIA_MUSTAFA"));
        Assert.Equal("/assets/images/uniques/MOB_ARABIA_KARKADANN.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("MOB_ARABIA_KARKADANN"));
        Assert.Equal("/assets/images/uniques/MOB_ARABIA_KHULOOD.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("MOB_ARABIA_KHULOOD"));
        Assert.Equal("/assets/images/uniques/MOB_RM_ROC.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("MOB_RM_ROC"));
        Assert.Equal("/assets/images/uniques/MOB_RM_ROC.png?v=sro3", SroIconMapper.GetUniquePortraitUrl("MOB_UNKNOWN_BOSS"));
    }
}
