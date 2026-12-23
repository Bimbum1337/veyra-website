using System.Collections.Frozen;

namespace Veyra.Web.Domain.Silkroad;

/// <summary>
/// Silkroad Online static reference lookups: degrees, races, genders, equipment slots,
/// SOX/Nova/Egyptian/Legend naming, Devil's Spirit bonuses, masteries, and TypeID classification.
/// </summary>
public static class SroReferenceData
{
    public static readonly FrozenDictionary<int, string> MasteryNames = new Dictionary<int, string>
    {
        [1] = "Cold",
        [2] = "Lightning",
        [3] = "Fire",
        [4] = "Force",
        [5] = "Bicheon",
        [6] = "Heuksal",
        [7] = "Pacheon",
        [11] = "Warrior",
        [12] = "Wizard",
        [13] = "Rogue",
        [14] = "Bard",
        [15] = "Warlock",
        [16] = "Cleric",
        // Actual _RefSkillMastery IDs used in _CharSkillMastery
        [257] = "Bicheon",
        [258] = "Heuksal",
        [259] = "Pacheon",
        [273] = "Cold",
        [274] = "Lightning",
        [275] = "Fire",
        [276] = "Force",
        [513] = "Warrior",
        [514] = "Wizard",
        [515] = "Rogue",
        [516] = "Warlock",
        [517] = "Bard",
        [518] = "Cleric",
    }.ToFrozenDictionary();

    public static readonly FrozenDictionary<int, string> SlotDetails = new Dictionary<int, string>
    {
        [0] = "Head",
        [1] = "Chest",
        [2] = "Shoulder",
        [3] = "Hands",
        [4] = "Legs",
        [5] = "Foot",
        [6] = "Weapon",
        [7] = "Shield",
        [9] = "Earring",
        [10] = "Necklace",
        [11] = "Ring",
        [12] = "Ring",
    }.ToFrozenDictionary();

    public static readonly FrozenDictionary<int, string> JobDegrees = new Dictionary<int, string>
    {
        [1] = "Lowest Quality",
        [2] = "Low Quality",
        [3] = "Medium Quality",
        [4] = "High Quality",
        [5] = "Highest Quality",
    }.ToFrozenDictionary();

    public static readonly FrozenDictionary<string, int> DevilTypes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        ["NASRUN"] = 5,
        ["NASRUN_BASIC"] = 25,
        ["NASRUN_BLUE"] = 25,
        ["NASRUN_RED"] = 25,
        ["NASRUN_YELLOW"] = 25,
        ["NASRUN_UNIQUE"] = 30,
        ["AMALRUN"] = 5,
        ["AMALRUN_BLUE"] = 25,
        ["AMALRUN_WHITE"] = 25,
        ["AMALRUN_YELLOW"] = 25,
        ["AMALRUN_UNIQUE"] = 30,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static readonly FrozenDictionary<int, string> FortressNames = new Dictionary<int, string>
    {
        [1] = "Jangan Fortress",
        [3] = "Hotan Fortress",
        [4] = "Bandit Fortress",
        [6] = "Constantinople Fortress",
    }.ToFrozenDictionary();

    private static readonly (string Marker, string Label)[] NovaSoxTypes =
    [
        ("SET_B_RARE", "Seal of Nova"),
        ("SET_A_RARE", "Seal of Nova"),
        ("A_RARE", "Seal of Nova"),
    ];

    private static readonly (string Marker, string Label)[] ClassicSoxTypes =
    [
        ("C_RARE", "Seal of Sun"),
        ("B_RARE", "Seal of Moon"),
        ("A_RARE", "Seal of Star"),
    ];

    private static readonly FrozenDictionary<int, string> SetARareNames = new Dictionary<int, string>
    {
        [0] = "Destruction",
        [1] = "Destruction",
        [2] = "Destruction",
        [3] = "Destruction",
        [4] = "Destruction",
        [5] = "Destruction",
        [6] = "Power",
        [7] = "Protection",
        [9] = "Myth",
        [10] = "Myth",
        [11] = "Myth",
        [12] = "Myth",
        [30] = "Myth",
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<int, string> SetBRareNames = new Dictionary<int, string>
    {
        [0] = "Immortality",
        [1] = "Immortality",
        [2] = "Immortality",
        [3] = "Immortality",
        [4] = "Immortality",
        [5] = "Immortality",
        [6] = "Fight",
        [7] = "Guard",
        [9] = "Legend",
        [10] = "Legend",
        [11] = "Legend",
        [12] = "Legend",
        [44] = "Legend",
    }.ToFrozenDictionary();

    public static string GetRaceName(int country) => country == 0 ? "Chinese" : "European";

    public static string GetGenderName(int reqGender) => reqGender switch
    {
        0 => "Female",
        1 => "Male",
        _ => string.Empty
    };

    public static int GetDegree(int itemClass) =>
        itemClass > 0 ? (int)Math.Ceiling(itemClass / 3.0) : 1;

    public static string GetDegreeLabel(int itemClass) => $"{GetDegree(itemClass)} degrees";

    public static int GetDegreeByLevel(int reqLevel) => reqLevel switch
    {
        >= 101 => 11,
        >= 90 => 10,
        >= 76 => 9,
        >= 64 => 8,
        >= 52 => 7,
        >= 42 => 6,
        >= 32 => 5,
        >= 24 => 4,
        >= 16 => 3,
        >= 8 => 2,
        _ => 1
    };

    public static string GetSoxType(string codeName, int itemClass)
    {
        if (string.IsNullOrEmpty(codeName)) return "Normal";

        if (codeName.Contains("LEGEND", StringComparison.OrdinalIgnoreCase))
            return "Seal of Legend";

        if (itemClass > 30)
        {
            foreach (var (marker, label) in NovaSoxTypes)
            {
                if (codeName.Contains(marker, StringComparison.OrdinalIgnoreCase))
                    return label;
            }
        }

        foreach (var (marker, label) in ClassicSoxTypes)
        {
            if (codeName.Contains(marker, StringComparison.OrdinalIgnoreCase))
                return label;
        }

        return "Normal";
    }

    public static string GetSoxName(string codeName, int slot)
    {
        if (string.IsNullOrEmpty(codeName)) return string.Empty;

        if (codeName.Contains("SET_A_RARE", StringComparison.OrdinalIgnoreCase) &&
            SetARareNames.TryGetValue(slot, out var aName))
            return aName;

        if (codeName.Contains("SET_B_RARE", StringComparison.OrdinalIgnoreCase) &&
            SetBRareNames.TryGetValue(slot, out var bName))
            return bName;

        return string.Empty;
    }

    public static int GetSoxTierWeight(string soxType, string soxName) => soxType switch
    {
        "Seal of Legend" => 5,
        "Seal of Sun" => 4,
        "Seal of Nova" when soxName is "Fight" or "Guard" or "Immortality" or "Legend" => 4,
        "Seal of Nova" => 3,
        "Seal of Moon" => 2,
        "Seal of Star" => 1,
        _ => 0
    };

    public static int GetDevilBonusPercent(string codeName)
    {
        if (string.IsNullOrEmpty(codeName)) return 0;
        var best = 0;
        foreach (var kv in DevilTypes)
        {
            if (codeName.Contains(kv.Key, StringComparison.OrdinalIgnoreCase) && kv.Value > best)
                best = kv.Value;
        }
        return best;
    }

    public static string GetMasteryName(int masteryId) =>
        MasteryNames.TryGetValue(masteryId, out var name) ? name : $"Mastery {masteryId}";

    public static string GetItemTypeName(int t1, int t2, int t3, int t4)
    {
        if (t1 != 3) return string.Empty;

        if (t2 == 1)
        {
            return t3 switch
            {
                1 => "Garment",
                2 => "Protector",
                3 => "Armor",
                4 => "Shield",
                5 or 12 => t4 switch
                {
                    1 => "Earring",
                    2 => "Necklace",
                    3 => "Ring",
                    _ => "Accessory"
                },
                6 => t4 switch
                {
                    2 => "Sword",
                    3 => "Blade",
                    4 => "Spear",
                    5 => "Glaive",
                    6 => "Bow",
                    7 => "Onehand sword",
                    8 => "Twohand sword",
                    9 => "Dual axe",
                    10 => "Dark staff",
                    11 => "Twohand staff",
                    12 => "Crossbow",
                    13 => "Dagger",
                    14 => "Harp",
                    15 => "Light staff",
                    16 => "Fortress Item",
                    _ => "Weapon"
                },
                7 => t4 switch
                {
                    1 or 6 => "Trader suit",
                    2 => "Thief suit",
                    3 or 7 => "Hunter suit",
                    5 => "PvP Suit",
                    _ => "Job suit"
                },
                9 => "Robe",
                10 => "Light armor",
                11 => "Heavy armor",
                13 => t4 switch
                {
                    1 => "Avatar Hat",
                    2 => "Avatar Dress",
                    3 => "Avatar Accessory",
                    4 => "Avatar Flag",
                    _ => "Avatar"
                },
                14 when t4 == 1 => "Devil's Spirit",
                _ => "Equipment"
            };
        }

        if (t2 == 2)
        {
            if (t3 == 1) return "Summon scroll";
            if (t3 == 2 && t4 == 0) return "Transform item";
            if (t3 == 3 && t4 == 1) return "Magic cube";
        }

        if (t2 == 3)
        {
            return t3 switch
            {
                1 => "Recovery pill/COS/Repair",
                2 => "Universal pill",
                3 => "Scroll/Item",
                4 => "Arrows/Bolts",
                5 => t4 == 0 ? "Gold" : "Money",
                10 => "Alchemy",
                11 => "Alchemy Material",
                _ => "Consumable"
            };
        }

        return string.Empty;
    }

    public static bool IsEquipment(int t1, int t2, int t3) =>
        t1 == 3 && t2 == 1 && t3 is (>= 1 and <= 6) or (>= 9 and <= 12);

    public static bool IsJobSuit(int t1, int t2, int t3) =>
        t1 == 3 && t2 == 1 && t3 == 7;

    public static bool IsDevilSpirit(int t1, int t2, int t3, int t4) =>
        t1 == 3 && t2 == 1 && t3 == 14 && t4 == 1;
}
