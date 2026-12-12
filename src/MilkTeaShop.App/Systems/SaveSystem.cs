using System.Text.Json;
using System.Text.Json.Serialization;
using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý tuần tự hóa, kiểm tra tính hợp lệ và đọc/ghi SaveData qua IStorageAdapter.
/// </summary>
public sealed class SaveSystem
{
    public SaveData CreateFromSession(GameSessionState session) =>
        new()
        {
            Day = session.Day,
            Money = session.Money,
            Reputation = Math.Clamp(session.Reputation, 1, GameConstants.MaxReputation),
            DrinkSpeedUpgradeLevel = session.DrinkSpeedUpgradeLevel,
            SnackSpeedUpgradeLevel = session.SnackSpeedUpgradeLevel,
            PatienceUpgradeLevel = session.PatienceUpgradeLevel,
            ShopExpansionLevel = session.ShopExpansionLevel,
            TotalCustomersServed = session.TotalCustomersServed,
            TotalOnlineOrdersCompleted = session.TotalOnlineOrdersCompleted,
            UnlockedMenuItemIds = session.UnlockedMenuItemIds.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            IsMuted = session.IsMuted,
            ActiveMusicTrackId = session.ActiveMusicTrackId,
            IsMusicPlaying = session.IsMusicPlaying
        };

    public void Save(IStorageAdapter storage, GameSessionState session)
    {
        var data = CreateFromSession(session);
        SaveData(storage, data);
    }

    public void SaveData(IStorageAdapter storage, SaveData data)
    {
        var json = JsonSerializer.Serialize(data, SaveDataJsonContext.Default.SaveData);
        storage.Save(GameConstants.SaveStorageKey, json);
    }

    public SaveData? Load(IStorageAdapter storage)
    {
        var raw = storage.Load(GameConstants.SaveStorageKey);
        return TryDeserialize(raw, out var data) ? data : null;
    }

    public void UpdateMuted(IStorageAdapter storage, bool isMuted)
    {
        var existing = Load(storage);
        if (existing is null)
        {
            return;
        }

        SaveData(storage, existing with { IsMuted = isMuted });
    }

    public void UpdateMusicSettings(IStorageAdapter storage, string trackId, bool isPlaying)
    {
        var existing = Load(storage);
        if (existing is null)
        {
            return;
        }

        SaveData(storage, existing with { ActiveMusicTrackId = trackId, IsMusicPlaying = isPlaying });
    }

    public void Clear(IStorageAdapter storage) =>
        storage.Remove(GameConstants.SaveStorageKey);

    public bool HasSeenTutorial(IStorageAdapter storage) =>
        string.Equals(storage.Load(GameConstants.TutorialSeenStorageKey), "1", StringComparison.Ordinal);

    public void MarkTutorialSeen(IStorageAdapter storage) =>
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

    public bool TryDeserialize(string? json, out SaveData? saveData)
    {
        saveData = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        SaveData? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize(json, SaveDataJsonContext.Default.SaveData);
        }
        catch (JsonException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }

        if (!IsValid(parsed))
        {
            return false;
        }

        saveData = parsed;
        return true;
    }

    public void ApplyToSession(SaveData data, GameSessionState session)
    {
        session.Day = data.Day;
        session.Money = data.Money;
        session.MaxReputation = GameConstants.MaxReputation;
        session.Reputation = data.Reputation;
        session.DrinkSpeedUpgradeLevel = data.DrinkSpeedUpgradeLevel;
        session.SnackSpeedUpgradeLevel = data.SnackSpeedUpgradeLevel;
        session.PatienceUpgradeLevel = data.PatienceUpgradeLevel;
        session.ShopExpansionLevel = data.ShopExpansionLevel;
        session.TotalCustomersServed = data.TotalCustomersServed;
        session.TotalOnlineOrdersCompleted = data.TotalOnlineOrdersCompleted;
        session.IsMuted = data.IsMuted;
        session.ActiveMusicTrackId = LofiMusicCatalog.ContainsTrack(data.ActiveMusicTrackId)
            ? data.ActiveMusicTrackId!
            : LofiMusicCatalog.DefaultTrackId;
        session.IsMusicPlaying = data.IsMusicPlaying;

        session.UnlockedMenuItemIds.Clear();
        session.UnlockedMenuItemIds.UnionWith(MenuCatalog.GetDefaultUnlockedIds());

        foreach (var id in data.UnlockedMenuItemIds)
        {
            if (MenuCatalog.ContainsMenuItem(id))
            {
                session.UnlockedMenuItemIds.Add(id);
            }
        }

        session.ResetForDay();
    }

    private static bool IsValid(SaveData? data)
    {
        if (data is null)
        {
            return false;
        }

        if (data.Day < GameConstants.InitialDay
            || data.Money < 0
            || data.TotalCustomersServed < 0
            || data.TotalOnlineOrdersCompleted < 0)
        {
            return false;
        }

        if (data.Reputation < 1 || data.Reputation > GameConstants.MaxReputation)
        {
            return false;
        }

        if (!IsValidUpgradeLevel(UpgradeCatalog.DrinkSpeedId, data.DrinkSpeedUpgradeLevel)
            || !IsValidUpgradeLevel(UpgradeCatalog.SnackSpeedId, data.SnackSpeedUpgradeLevel)
            || !IsValidUpgradeLevel(UpgradeCatalog.PatienceId, data.PatienceUpgradeLevel)
            || !IsValidUpgradeLevel(UpgradeCatalog.ShopExpansionId, data.ShopExpansionLevel))
        {
            return false;
        }

        if (data.UnlockedMenuItemIds is null || data.UnlockedMenuItemIds.Count == 0)
        {
            return false;
        }

        var unlockedSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in data.UnlockedMenuItemIds)
        {
            if (string.IsNullOrEmpty(id) || !MenuCatalog.ContainsMenuItem(id))
            {
                return false;
            }
            unlockedSet.Add(id);
        }

        string[] requiredLegacyDefaults =
        [
            MenuCatalog.DrinkPearlMilkTeaId,
            MenuCatalog.DrinkPeachTeaId,
            MenuCatalog.SnackFriedFishBallsId,
            MenuCatalog.SnackMixedRicePaperId
        ];
        foreach (var defaultId in requiredLegacyDefaults)
        {
            if (!unlockedSet.Contains(defaultId))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsValidUpgradeLevel(string upgradeId, int level)
    {
        var upgrade = UpgradeCatalog.FindUpgrade(upgradeId);
        return upgrade is not null && level >= 0 && level <= upgrade.MaxLevel;
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(SaveData))]
internal sealed partial class SaveDataJsonContext : JsonSerializerContext;
