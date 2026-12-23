using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class CharacterCompareService
{
    private readonly IShardRepository _shardRepo;

    public CharacterCompareService(IShardRepository shardRepo)
    {
        _shardRepo = shardRepo;
    }

    public async Task<(CharacterCompareResponse? Result, string? Error, int StatusCode)> CompareAsync(
        string? leftName,
        string? rightName,
        CancellationToken ct = default)
    {
        var lName = leftName?.Trim();
        var rName = rightName?.Trim();
        if (string.IsNullOrWhiteSpace(lName) || string.IsNullOrWhiteSpace(rName))
            return (null, "Both 'left' and 'right' character names are required.", 400);

        var leftTask = _shardRepo.GetCharacterProfileAsync(lName, ct);
        var rightTask = _shardRepo.GetCharacterProfileAsync(rName, ct);
        await Task.WhenAll(leftTask, rightTask);

        var left = leftTask.Result;
        if (left is null)
            return (null, $"Character '{lName}' was not found.", 404);

        var right = rightTask.Result;
        if (right is null)
            return (null, $"Character '{rName}' was not found.", 404);

        var comparison = ComputeComparison(left, right);
        return (new CharacterCompareResponse(left, right, comparison), null, 200);
    }

    public static CharacterCompareMetrics ComputeComparison(CharacterProfile left, CharacterProfile right)
    {
        var leftAvgPlus = GetAveragePlus(left.Equipment);
        var rightAvgPlus = GetAveragePlus(right.Equipment);

        var leftWeaponPlus = GetWeaponPlus(left.Equipment);
        var rightWeaponPlus = GetWeaponPlus(right.Equipment);

        var itemPointsDelta = left.ItemPoints - right.ItemPoints;
        var avgPlusDelta = Math.Round(leftAvgPlus - rightAvgPlus, 2);
        var weaponPlusDelta = leftWeaponPlus - rightWeaponPlus;
        var levelDelta = left.Level - right.Level;
        var hpDelta = left.Hp - right.Hp;
        var mpDelta = left.Mp - right.Mp;
        var strDelta = left.Strength - right.Strength;
        var intDelta = left.Intellect - right.Intellect;
        var pvpKillsDelta = left.PvpKills - right.PvpKills;
        var jobKillsDelta = left.JobKills - right.JobKills;
        var uniqueKillsDelta = left.UniqueKills - right.UniqueKills;

        var winners = new CharacterCompareWinners(
            ItemPoints: PickWinner(left.ItemPoints, right.ItemPoints),
            Level: PickWinner(left.Level, right.Level),
            GearPlus: PickWinner(leftAvgPlus, rightAvgPlus),
            Hp: PickWinner(left.Hp, right.Hp),
            Mp: PickWinner(left.Mp, right.Mp),
            PvpKills: PickWinner(left.PvpKills, right.PvpKills),
            UniqueKills: PickWinner(left.UniqueKills, right.UniqueKills));

        return new CharacterCompareMetrics(
            itemPointsDelta,
            avgPlusDelta,
            weaponPlusDelta,
            levelDelta,
            hpDelta,
            mpDelta,
            strDelta,
            intDelta,
            pvpKillsDelta,
            jobKillsDelta,
            uniqueKillsDelta,
            winners);
    }

    private static double GetAveragePlus(IReadOnlyList<EquipmentItem> gear)
    {
        if (gear.Count == 0) return 0;
        return gear.Average(i => i.OptLevel + Math.Max(0, i.Advance));
    }

    private static int GetWeaponPlus(IReadOnlyList<EquipmentItem> gear)
    {
        var weapon = gear.FirstOrDefault(i => i.Slot == 6);
        return weapon is null ? 0 : weapon.OptLevel + Math.Max(0, weapon.Advance);
    }

    private static string PickWinner(double leftVal, double rightVal)
    {
        if (Math.Abs(leftVal - rightVal) < 0.0001) return "tie";
        return leftVal > rightVal ? "left" : "right";
    }
}
