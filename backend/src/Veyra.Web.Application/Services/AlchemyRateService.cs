using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class AlchemyRateService
{
    private readonly IVanguardRepository _vanguardRepo;

    public AlchemyRateService(IVanguardRepository vanguardRepo)
    {
        _vanguardRepo = vanguardRepo;
    }

    public static readonly IReadOnlyList<AlchemyPlusRate> DefaultRates =
    [
        new(1,  100m, 0m,  100m),
        new(2,  80m,  15m, 95m),
        new(3,  65m,  15m, 80m),
        new(4,  50m,  15m, 65m),
        new(5,  38m,  12m, 50m),
        new(6,  28m,  12m, 40m),
        new(7,  20m,  10m, 30m),
        new(8,  14m,  8m,  22m),
        new(9,  10m,  6m,  16m),
        new(10, 7m,   5m,  12m),
        new(11, 5m,   4m,  9m),
        new(12, 3.5m, 3m,  6.5m),
        new(13, 2.5m, 2m,  4.5m),
        new(14, 1.5m, 1.5m, 3m),
        new(15, 1m,   1m,  2m),
    ];

    public static readonly IReadOnlyList<AlchemyStoneNote> DefaultStones =
    [
        new("Immortal Stone", "Prevents item destruction when enhancement fails at +5 or higher.", "Mandatory before attempting +6 and above on SOX/Nova gear."),
        new("Astral Stone", "Preserves the minimum +4 enhancement level if an attempt fails.", "Pair with Immortal Stone when pushing +7 to +12+."),
        new("Steady Stone", "Prevents durability loss (repair invalidation) on failed alchemy attempts.", "Recommended for rare weapons and high-degree armor pieces."),
        new("Lucky Stone", "Increases elixir success probability slightly for the next attempt.", "Optional edge on mid-to-high enhancement tiers."),
        new("Proof Stone", "Protects against enhancement downgrade penalties on specialized upgrades.", "Best saved for end-game capstone attempts."),
    ];

    public static readonly IReadOnlyList<AlchemyFeatureNote> DefaultSpecialSystems =
    [
        new("Wheel of Fate", "Bonus enhancement event / fortune roll granting extra protection or upgraded alchemy odds when triggered."),
        new("Wheel of Fortune", "In-game reward spin system awarding alchemy stones, powders, elixirs, and rare consumables."),
        new("Feather Pen", "Allows players to record and restore or adjust advanced enhancement attributes with balanced guild/server rules."),
    ];

    public async Task<AlchemyRatesResponse> GetRatesAsync(CancellationToken ct = default)
    {
        var (elixirRows, powderRows) = await _vanguardRepo.GetRawAlchemyRatesAsync(ct);
        return BuildResponse(elixirRows, powderRows);
    }

    public static AlchemyRatesResponse BuildResponse(
        IReadOnlyList<RawAlchemyElixirRateRow> elixirRows,
        IReadOnlyList<RawAlchemyPowderRateRow> powderRows)
    {
        if (elixirRows.Count == 0 && powderRows.Count == 0)
        {
            return new AlchemyRatesResponse("default", DefaultRates, DefaultStones, DefaultSpecialSystems);
        }

        // Normalize raw DB rates (stored as integer percentage or per-mille/basis points)
        var elixirByPlus = elixirRows
            .GroupBy(r => (int)r.Plus)
            .ToDictionary(g => g.Key, g => NormalizePercent(g.Max(x => x.SuccessRate)));

        var powderByPlus = powderRows
            .GroupBy(r => (int)r.Plus)
            .ToDictionary(g => g.Key, g => NormalizePercent(g.Max(x => x.SuccessRate)));

        var allPlusLevels = elixirByPlus.Keys
            .Union(powderByPlus.Keys)
            .Where(p => p is >= 1 and <= 20)
            .OrderBy(p => p)
            .ToList();

        var rates = new List<AlchemyPlusRate>(allPlusLevels.Count);
        foreach (var plus in allPlusLevels)
        {
            var fallback = DefaultRates.FirstOrDefault(d => d.Plus == plus);
            var basePct = elixirByPlus.TryGetValue(plus, out var eVal) ? eVal : (fallback?.BaseChancePercent ?? 0m);
            var powderBonus = powderByPlus.TryGetValue(plus, out var pVal) ? pVal : (fallback?.LuckyPowderBonusPercent ?? 0m);
            var total = Math.Min(100m, basePct + powderBonus);
            rates.Add(new AlchemyPlusRate(plus, basePct, powderBonus, total));
        }

        return new AlchemyRatesResponse("db", rates, DefaultStones, DefaultSpecialSystems);
    }

    private static decimal NormalizePercent(int rawRate)
    {
        if (rawRate <= 0) return 0m;
        // Standard SRO-R integer storage: 0..100 as %, 101..10000 as basis points (x100)
        if (rawRate > 100)
            return Math.Round(Math.Min(10000, rawRate) / 100m, 2);
        return rawRate;
    }
}
