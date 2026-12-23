using Veyra.Web.Application.Common;
using Veyra.Web.Application.Silkroad;
using Veyra.Web.Domain.Silkroad;
using Xunit;

namespace Veyra.Web.Tests;

public class SroItemStatsDecoderTests
{
    private static RawItemRow CreateSwordRow(byte optLevel = 7, long variance = 0, int advance = 2,
        long magParam1 = 0, long magParam2 = 0, string codeName = "ITEM_CH_SWORD_11_SET_B_RARE", int itemClass = 33) => new(
        Slot: 6, ItemId64: 1001, RefItemId: 500, OptLevel: optLevel, Variance: variance, Data: 0, Advance: advance,
        MagParam1: magParam1, MagParam2: magParam2, MagParam3: 0, MagParam4: 0,
        MagParam5: 0, MagParam6: 0, MagParam7: 0, MagParam8: 0,
        MagParam9: 0, MagParam10: 0, MagParam11: 0, MagParam12: 0,
        CodeName128: codeName, NameStrID128: "SN_TEST_SWORD", AssocFileIcon128: "icon\\item\\china\\weapon\\sword_11.ddj",
        TypeID1: 3, TypeID2: 1, TypeID3: 6, TypeID4: 2,
        Country: 0, Rarity: 2, ReqLevel1: 101, ReqLevelType2: 5, ReqLevel2: 101,
        MaxStack: 1, ReqGender: 2, ItemClass: itemClass,
        Dur_L: 100, Dur_U: 150, PD_L: 0, PD_U: 0, PDInc: 0, ER_L: 0, ER_U: 0, ERInc: 0,
        PAR_L: 0, PAR_U: 0, PARInc: 0, BR_L: 0, BR_U: 0, MD_L: 0, MD_U: 0, MDInc: 0,
        MAR_L: 0, MAR_U: 0, MARInc: 0, PDStr_L: 0, PDStr_U: 0, MDInt_L: 0, MDInt_U: 0,
        PAttackMin_L: 1000, PAttackMin_U: 1200, PAttackMax_L: 1300, PAttackMax_U: 1500, PAttackInc: 50,
        MAttackMin_L: 900, MAttackMin_U: 1100, MAttackMax_L: 1150, MAttackMax_U: 1350, MAttackInc: 45,
        PAStrMin_L: 300, PAStrMin_U: 400, PAStrMax_L: 400, PAStrMax_U: 500,
        MAInt_Min_L: 350, MAInt_Min_U: 450, MAInt_Max_L: 450, MAInt_Max_U: 550,
        HR_L: 250, HR_U: 300, HRInc: 2, CHR_L: 10, CHR_U: 20);

    [Fact]
    public void CatalogContainsAll594MagOptDefinitions()
    {
        Assert.True(SroMagOptCatalog.Definitions.Count >= 594);
        Assert.True(SroMagOptCatalog.TryGet(594, out var def));
        Assert.Equal("MATTR_SELF_PARTY_DAMAGE_ABS_INC_TITLE", def.Name);
    }

    [Fact]
    public void VariancePercentExtracts5BitSegments()
    {
        // Max 5-bit value (31) at index 0 -> 100%
        Assert.Equal(100, SroItemStatsDecoder.VariancePercent(31L, 0));
        // Max 5-bit value at index 4 (Phy Attack) -> 100%
        Assert.Equal(100, SroItemStatsDecoder.VariancePercent(31L << (4 * 5), 4));
        // Zero variance -> 0%
        Assert.Equal(0, SroItemStatsDecoder.VariancePercent(0, 4));
    }

    [Fact]
    public void DecodesWhiteStatsAdvanceAndSoxTier()
    {
        long maxPhyVar = 31L << (4 * 5); // 100% Phy Attack
        var row = CreateSwordRow(optLevel: 7, variance: maxPhyVar, advance: 2);
        var stats = SroItemStatsDecoder.Decode(row, slot: 6);

        Assert.Equal("Sword", stats.ItemType);
        Assert.Equal("11 degrees", stats.Degree);
        Assert.Equal("Chinese", stats.Race);
        Assert.Equal("Seal of Nova", stats.SoxType);
        Assert.Equal("Fight", stats.SoxName);
        Assert.Equal(2, stats.Advance);
        Assert.Contains("(+100%)", stats.PhyAttack);
        Assert.True(stats.ItemPoints > 0);
        Assert.Equal("Bicheon Mastery 101", stats.MasteryLevel);
    }

    [Fact]
    public void DecodesBlueStatsAndRepairInvalidFlag()
    {
        // Find a MATTR_STR definition to construct a realistic MagParam
        var strEntry = SroMagOptCatalog.Definitions.First(kv => kv.Value.Name == "MATTR_STR" && kv.Value.MLevel == 10);
        long strParam = ((long)7 << 32) | (uint)strEntry.Key;
        var row = CreateSwordRow(magParam1: strParam, magParam2: 65);

        var stats = SroItemStatsDecoder.Decode(row, slot: 6);
        Assert.Contains(stats.Blues, b => b.Desc.Contains("Str 7", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(stats.Blues, b => b.IsNegative && b.Desc.Contains("Repair invalid"));
    }

    [Fact]
    public void IconMapperNormalizesLegacyDdjPaths()
    {
        Assert.Equal("/assets/images/sro/item/china/weapon/sword_11.png",
            SroIconMapper.NormalizeItemIcon(@"icon\item\china\weapon\sword_11.ddj"));
    }

    [Fact]
    public void RawItemRowSupportsParameterlessDapperConstruction()
    {
        var ctor = typeof(RawItemRow).GetConstructor(Type.EmptyTypes);
        Assert.NotNull(ctor);
        var row = new RawItemRow
        {
            Slot = 6,
            ItemId64 = 42,
            RefItemId = 100,
            OptLevel = 7,
            CodeName128 = "ITEM_CH_SWORD_11_SET_B_RARE",
            AssocFileIcon128 = "item\\china\\weapon\\sword_11.ddj",
            TypeID1 = 3, TypeID2 = 1, TypeID3 = 6, TypeID4 = 2,
            Rarity = 2, ReqLevel1 = 101, ItemClass = 33
        };
        var stats = SroItemStatsDecoder.Decode(row, slot: 6);
        Assert.Equal("Sword", stats.ItemType);
        Assert.Equal("11 degrees", stats.Degree);
    }
}
