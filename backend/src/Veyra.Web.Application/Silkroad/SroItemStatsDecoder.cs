using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;
using Veyra.Web.Domain.Silkroad;

namespace Veyra.Web.Application.Silkroad;

/// <summary>
/// Decodes Silkroad Online item white stats (5-bit Variance indices 0..6 + OptLevel increments),
/// blue stats (MagParam1..12 incl. MATTR_REPAIR, percentages against mValue, sort order, negative flags),
/// Advanced Elixir (BindingOptValue), timed expiry, SOX/Legend tier, and Item Points scoring.
/// </summary>
public static class SroItemStatsDecoder
{
    private static readonly HashSet<string> ExcludedBlueNames = new(StringComparer.Ordinal)
    {
        "MATTR_PET_RESIST_FEAR",
        "MATTR_PET_RESIST_SLEEP"
    };

    public static int VariancePercent(long variance, int index)
    {
        if (variance <= 0 || index < 0) return 0;
        var shift = index * 5;
        if (shift >= 63) return 0;
        var raw = (int)((variance >> shift) & 0x1FL);
        var pct = (int)Math.Floor(raw * 3.23);
        return Math.Clamp(pct, 0, 100);
    }

    public static DecodedItemStats Decode(RawItemRow row, int slot)
    {
        var itemType = SroReferenceData.GetItemTypeName(row.TypeID1, row.TypeID2, row.TypeID3, row.TypeID4);
        if (string.IsNullOrEmpty(itemType))
            itemType = row.TypeID2 == 1 ? "Equipment" : "Item";

        var degreeNum = SroReferenceData.GetDegree(row.ItemClass);
        var degreeLabel = $"{degreeNum} degrees";
        var race = SroReferenceData.GetRaceName(row.Country);
        var gender = SroReferenceData.GetGenderName(row.ReqGender);
        var soxType = SroReferenceData.GetSoxType(row.CodeName128, row.ItemClass);
        var soxName = SroReferenceData.GetSoxName(row.CodeName128, slot);
        var mountingPart = SroReferenceData.SlotDetails.TryGetValue(slot, out var mp) ? mp : string.Empty;

        var masteryLevel = string.Empty;
        if (row.ReqLevelType2 > 0 && row.ReqLevel2 > 0)
            masteryLevel = $"{SroReferenceData.GetMasteryName(row.ReqLevelType2)} Mastery {row.ReqLevel2}";

        var timeEnd = DecodeTimeEnd(row.Data);
        var amount = row.MaxStack > 1 ? Math.Max(0, row.Data) : 0;

        int optLevel = row.OptLevel;
        int advance = Math.Max(0, row.Advance);
        int effectivePlus = optLevel + advance;
        long variance = Math.Max(0, row.Variance);

        string? phyAtk = null, magAtk = null, phyDef = null, magDef = null;
        string? durability = null, parry = null, hit = null, critical = null, block = null;
        string? phyReinf = null, magReinf = null, phyAbs = null, magAbs = null;

        // Phy Attack (Variance index 4)
        if (row.PAttackMin_L > 0 && row.PAttackMax_L > 0)
        {
            var p = VariancePercent(variance, 4);
            var min = row.PAttackMin_L + row.PAttackInc * effectivePlus + (row.PAttackMin_U - row.PAttackMin_L) * p / 100.0;
            var max = row.PAttackMax_L + row.PAttackInc * effectivePlus + (row.PAttackMax_U - row.PAttackMax_L) * p / 100.0;
            phyAtk = $"Phy. atk. pwr. {Math.Round(min)} ~ {Math.Round(max)} (+{p}%)";
        }

        // Mag Attack (Variance index 5)
        if (row.MAttackMin_L > 0 && row.MAttackMax_L > 0)
        {
            var p = VariancePercent(variance, 5);
            var min = row.MAttackMin_L + row.MAttackInc * effectivePlus + (row.MAttackMin_U - row.MAttackMin_L) * p / 100.0;
            var max = row.MAttackMax_L + row.MAttackInc * effectivePlus + (row.MAttackMax_U - row.MAttackMax_L) * p / 100.0;
            magAtk = $"Mag. atk. pwr. {Math.Round(min)} ~ {Math.Round(max)} (+{p}%)";
        }

        // Phy Defense (Variance index 3)
        if (row.PD_L > 0)
        {
            var p = VariancePercent(variance, 3);
            var val = row.PD_L + row.PDInc * effectivePlus + (row.PD_U - row.PD_L) * p / 100.0;
            phyDef = $"Phy. def. pwr. {Math.Round(val, 1)} (+{p}%)";
        }

        // Mag Defense (Variance index 4)
        if (row.MD_L > 0)
        {
            var p = VariancePercent(variance, 4);
            var val = row.MD_L + row.MDInc * effectivePlus + (row.MD_U - row.MD_L) * p / 100.0;
            magDef = $"Mag. def. pwr. {Math.Round(val, 1)} (+{p}%)";
        }

        // Durability (Variance index 0)
        if (row.Dur_L > 0)
        {
            var p = VariancePercent(variance, 0);
            var val = row.Dur_L + (row.Dur_U - row.Dur_L) * p / 100.0;
            durability = $"Durability {Math.Round(val)}/{Math.Round(val)} (+{p}%)";
        }

        // Parry (Variance index 5)
        if (row.ER_L > 0)
        {
            var p = VariancePercent(variance, 5);
            var val = row.ER_L + row.ERInc * effectivePlus + (row.ER_U - row.ER_L) * p / 100.0;
            parry = $"Parry rate {Math.Round(val)} (+{p}%)";
        }

        // Hit / Attack Rate (Variance index 3)
        if (row.HR_L > 0)
        {
            var p = VariancePercent(variance, 3);
            var val = row.HR_L + row.HRInc * effectivePlus + (row.HR_U - row.HR_L) * p / 100.0;
            hit = $"Attack rate {Math.Round(val)} (+{p}%)";
        }

        // Critical (Variance index 6)
        if (row.CHR_L > 0)
        {
            var p = VariancePercent(variance, 6);
            var val = row.CHR_L + (row.CHR_U - row.CHR_L) * p / 100.0;
            critical = $"Critical {Math.Round(val)} (+{p}%)";
        }

        // Block (Variance index 3)
        if (row.BR_L > 0)
        {
            var p = VariancePercent(variance, 3);
            var val = row.BR_L + (row.BR_U - row.BR_L) * p / 100.0;
            block = $"Blocking ratio {Math.Round(val)} (+{p}%)";
        }

        // Weapon reinforce (indices 1 & 2)
        if (row.PAStrMin_L > 0 && row.PAStrMax_L > 0)
        {
            var p = VariancePercent(variance, 1);
            var min = row.PAStrMin_L + (row.PAStrMin_U - row.PAStrMin_L) * p / 100.0;
            phyReinf = $"Phy. reinforce {Math.Round(min / 10.0, 1)} % (+{p}%)";
        }
        if (row.MAInt_Min_L > 0 && row.MAInt_Max_L > 0)
        {
            var p = VariancePercent(variance, 2);
            var min = row.MAInt_Min_L + (row.MAInt_Min_U - row.MAInt_Min_L) * p / 100.0;
            magReinf = $"Mag. reinforce {Math.Round(min / 10.0, 1)} % (+{p}%)";
        }

        // Armor/Set reinforce (indices 1 & 2)
        if (row.PDStr_L > 0)
        {
            var p = VariancePercent(variance, 1);
            var val = row.PDStr_L + (row.PDStr_U - row.PDStr_L) * p / 100.0;
            phyReinf = $"Phy. reinforce {Math.Round(val / 10.0, 1)} % (+{p}%)";
        }
        if (row.MDInt_L > 0)
        {
            var p = VariancePercent(variance, 2);
            var val = row.MDInt_L + (row.MDInt_U - row.MDInt_L) * p / 100.0;
            magReinf = $"Mag. reinforce {Math.Round(val / 10.0, 1)} % (+{p}%)";
        }

        // Absorption (indices 0 & 1)
        if (row.PAR_L > 0)
        {
            var p = VariancePercent(variance, 0);
            var val = row.PAR_L + row.PARInc * effectivePlus + (row.PAR_U - row.PAR_L) * p / 100.0;
            phyAbs = $"Phy. absorption {Math.Round(val / 10.0, 1)}% (+{p}%)";
        }
        if (row.MAR_L > 0)
        {
            var p = VariancePercent(variance, 1);
            var val = row.MAR_L + row.MARInc * effectivePlus + (row.MAR_U - row.MAR_L) * p / 100.0;
            magAbs = $"Mag. absorption {Math.Round(val / 10.0, 1)}% (+{p}%)";
        }

        var blues = DecodeBlueStats(
            row.MagParam1, row.MagParam2, row.MagParam3, row.MagParam4,
            row.MagParam5, row.MagParam6, row.MagParam7, row.MagParam8,
            row.MagParam9, row.MagParam10, row.MagParam11, row.MagParam12);

        var itemPoints = CalculateItemPoints(row, effectivePlus, soxType, soxName, blues);

        return new DecodedItemStats(
            ItemType: itemType,
            Degree: degreeLabel,
            DegreeNumber: degreeNum,
            Race: race,
            Gender: gender,
            SoxType: soxType,
            SoxName: soxName,
            ReqLevel: row.ReqLevel1,
            Advance: advance,
            MountingPart: mountingPart,
            MasteryLevel: masteryLevel,
            TimeEnd: timeEnd,
            Amount: amount,
            ItemPoints: itemPoints,
            PhyAttack: phyAtk,
            MagAttack: magAtk,
            PhyDefense: phyDef,
            MagDefense: magDef,
            Durability: durability,
            Parry: parry,
            Hit: hit,
            Critical: critical,
            Block: block,
            PhyReinforce: phyReinf,
            MagReinforce: magReinf,
            PhyAbsorption: phyAbs,
            MagAbsorption: magAbs,
            Blues: blues);
    }

    public static EquipmentItem MapEquipmentItem(RawItemRow row, ISroLocalizationProvider localization)
    {
        var stats = Decode(row, row.Slot);
        var name = localization.Resolve(row.NameStrID128, row.CodeName128);
        var iconUrl = SroIconMapper.NormalizeItemIcon(row.AssocFileIcon128);

        return new EquipmentItem(
            Slot: row.Slot,
            ItemId64: row.ItemId64,
            RefItemId: row.RefItemId,
            CodeName: row.CodeName128,
            Name: name,
            IconUrl: iconUrl,
            OptLevel: row.OptLevel,
            Advance: row.Advance,
            Variance: row.Variance,
            Data: row.Data,
            Rarity: row.Rarity,
            ItemClass: row.ItemClass,
            SoxType: stats.SoxType,
            SoxName: stats.SoxName,
            ItemPoints: stats.ItemPoints,
            Stats: stats);
    }

    public static IReadOnlyList<DecodedBlueStat> DecodeBlueStats(params long[] magParams)
    {
        var list = new List<DecodedBlueStat>(magParams.Length);

        foreach (var magParam in magParams)
        {
            if (magParam <= 1) continue;

            if (magParam == 65)
            {
                list.Add(new DecodedBlueStat("Repair invalid (Maximum durability 400% increase)", true, 0));
                continue;
            }

            var id = (int)(magParam & 0xFFFFFFFFL);
            var value = (magParam >> 32) & 0xFFFL;

            if (!SroMagOptCatalog.TryGet(id, out var def))
                continue;

            if (ExcludedBlueNames.Contains(def.Name))
                continue;

            if (string.Equals(def.Name, "MATTR_REPAIR", StringComparison.Ordinal))
                value = Math.Max(0, value - 1);

            var isNegative = string.Equals(def.Name, "MATTR_DEC_MAXDUR", StringComparison.Ordinal) ||
                             (string.Equals(def.Name, "MATTR_DUR", StringComparison.Ordinal) && value == 400);

            var desc = def.Desc.Replace("%desc%", value.ToString(), StringComparison.Ordinal);

            if (def.MValue > 0 && value > 0)
            {
                double bonus = def.MValue > 1
                    ? Math.Ceiling(((double)(value - 1) / (def.MValue - 1)) * 100.0)
                    : 0;
                if (bonus < 0) bonus = 0;
                desc += $" (+{bonus}%)";
            }

            list.Add(new DecodedBlueStat(desc, isNegative, def.SortKey));
        }

        return list.OrderBy(x => x.SortKey).ToList();
    }

    public static int CalculateItemPoints(
        RawItemRow row,
        int effectivePlus,
        string soxType,
        string soxName,
        IReadOnlyList<DecodedBlueStat> blues)
    {
        if (!SroReferenceData.IsEquipment(row.TypeID1, row.TypeID2, row.TypeID3) &&
            !SroReferenceData.IsDevilSpirit(row.TypeID1, row.TypeID2, row.TypeID3, row.TypeID4))
            return 0;

        var degree = SroReferenceData.GetDegree(row.ItemClass);
        var tierWeight = SroReferenceData.GetSoxTierWeight(soxType, soxName);
        var blueCount = blues.Count(b => !b.IsNegative);
        var weaponBonus = row.TypeID3 == 6 ? 12 : (row.TypeID3 == 4 ? 6 : 0);
        var devilBonus = SroReferenceData.GetDevilBonusPercent(row.CodeName128) / 2;

        // Weighted transparent scoring formula matching Silkroad gear progression
        var score = (degree * 10)
                  + (effectivePlus * 14)
                  + (tierWeight * 25)
                  + (blueCount * 4)
                  + weaponBonus
                  + devilBonus;

        return Math.Max(0, score);
    }

    private static string DecodeTimeEnd(int data)
    {
        if (data <= 1_600_000_000) return string.Empty;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (now >= data) return "Expired";
        var span = TimeSpan.FromSeconds(data - now);
        return $"{span.Days}Day {span.Hours}Hour";
    }
}
