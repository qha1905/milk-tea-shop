using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý tương tác trong Shop Phase (mua UpgradeItem và chuyển sang ngày tiếp theo).
/// </summary>
public sealed class ShopPhaseSystem
{
    public bool Update(
        GameSessionState session,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        if (!input.JustPressed)
        {
            return false;
        }

        foreach (var hitbox in hitboxes)
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.NextDayButton)
            {
                StartNextDay(session, pendingSounds);
                return true;
            }

            if (HitboxIds.TryParseSuffix(hitbox.Id, HitboxIds.UpgradeButtonPrefix, out var upgradeId))
            {
                TryPurchaseUpgrade(session, upgradeId, pendingSounds);
                return false;
            }
        }

        return false;
    }

    public bool TryPurchaseUpgrade(GameSessionState session, string upgradeId, List<SoundEvent> pendingSounds)
    {
        var upgrade = UpgradeCatalog.FindUpgrade(upgradeId);
        if (upgrade is null)
        {
            return false;
        }

        var nextPrice = UpgradeCatalog.GetNextPrice(session, upgrade);
        var requiredLevel = UpgradeCatalog.GetRequiredShopLevel(session, upgrade);
        if (nextPrice is null
            || session.Money < nextPrice.Value
            || (requiredLevel is not null && session.ShopLevel < requiredLevel.Value))
        {
            return false;
        }

        session.Money -= nextPrice.Value;
        UpgradeCatalog.ApplyUpgrade(session, upgrade);
        pendingSounds.Add(SoundEvent.DayComplete);
        return true;
    }

    private static void StartNextDay(GameSessionState session, List<SoundEvent> pendingSounds)
    {
        session.Day++;
        if (session.Reputation < session.MaxReputation)
        {
            session.Reputation = Math.Min(session.MaxReputation, session.Reputation + 1);
        }

        session.ResetForDay();
        pendingSounds.Add(SoundEvent.Click);
    }
}
