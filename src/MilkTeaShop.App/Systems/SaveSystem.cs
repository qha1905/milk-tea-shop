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

    public MidDaySaveData CreateMidDayFromSession(GameSessionState session, bool isInShop) =>
        new()
        {
            Day = session.Day,
            Money = session.Money,
            Reputation = Math.Clamp(session.Reputation, 1, GameConstants.MaxReputation),
            TimeRemaining = Math.Clamp(session.TimeRemaining, 0, GameConstants.ServingDurationSeconds),
            DayRevenue = Math.Max(0, session.DayRevenue),
            CustomersServed = Math.Max(0, session.CustomersServed),
            TotalCustomersServed = Math.Max(0, session.TotalCustomersServed),
            OnlineOrdersCompleted = Math.Max(0, session.OnlineOrdersCompleted),
            TotalOnlineOrdersCompleted = Math.Max(0, session.TotalOnlineOrdersCompleted),
            CustomersLost = Math.Max(0, session.CustomersLost),
            IsInShop = isInShop,
            DrinkSpeedUpgradeLevel = session.DrinkSpeedUpgradeLevel,
            SnackSpeedUpgradeLevel = session.SnackSpeedUpgradeLevel,
            PatienceUpgradeLevel = session.PatienceUpgradeLevel,
            ShopExpansionLevel = session.ShopExpansionLevel,
            UnlockedMenuItemIds = session.UnlockedMenuItemIds.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            IsMuted = session.IsMuted,
            ActiveMusicTrackId = session.ActiveMusicTrackId,
            IsMusicPlaying = session.IsMusicPlaying
        };

    public void SaveMidDay(IStorageAdapter storage, GameSessionState session, bool isInShop)
    {
        var data = CreateMidDayFromSession(session, isInShop);
        SaveMidDayData(storage, data);
    }

    public void SaveMidDayData(IStorageAdapter storage, MidDaySaveData data)
    {
        var json = JsonSerializer.Serialize(data, SaveDataJsonContext.Default.MidDaySaveData);
        storage.Save(GameConstants.MidDaySaveStorageKey, json);
    }

    public MidDaySaveData? LoadMidDay(IStorageAdapter storage)
    {
        var raw = storage.Load(GameConstants.MidDaySaveStorageKey);
        return TryDeserializeMidDay(raw, out var data) ? data : null;
    }

    public void ClearMidDay(IStorageAdapter storage) =>
        storage.Remove(GameConstants.MidDaySaveStorageKey);

    public string? GetLatestSaveSummary(IStorageAdapter storage)
    {
        var midDay = LoadMidDay(storage);
        if (midDay is not null)
        {
            var moneyText = CurrencyFormatter.FormatVnd(midDay.Money);
            return midDay.IsInShop
                ? $"Đã lưu: Tổng kết Ngày {midDay.Day} • {moneyText} • {midDay.Reputation}/{GameConstants.MaxReputation} ♥"
                : $"Đã lưu: Ngày {midDay.Day} • {DayTimeClock.FormatClock(midDay.TimeRemaining)} • {moneyText} • {midDay.Reputation}/{GameConstants.MaxReputation} ♥";
        }

        var startOfDay = Load(storage);
        if (startOfDay is not null)
        {
            var moneyText = CurrencyFormatter.FormatVnd(startOfDay.Money);
            return $"Đã lưu: Ngày {startOfDay.Day} • 08:00 • {moneyText} • {startOfDay.Reputation}/{GameConstants.MaxReputation} ♥";
        }

        return null;
    }

    public void UpdateMuted(IStorageAdapter storage, bool isMuted)
    {
        var existing = Load(storage);
        if (existing is not null)
        {
            SaveData(storage, existing with { IsMuted = isMuted });
        }

        var existingMidDay = LoadMidDay(storage);
        if (existingMidDay is not null)
        {
            SaveMidDayData(storage, existingMidDay with { IsMuted = isMuted });
        }
    }

    public void UpdateMusicSettings(IStorageAdapter storage, string trackId, bool isPlaying)
    {
        var existing = Load(storage);
        if (existing is not null)
        {
            SaveData(storage, existing with { ActiveMusicTrackId = trackId, IsMusicPlaying = isPlaying });
        }

        var existingMidDay = LoadMidDay(storage);
        if (existingMidDay is not null)
        {
            SaveMidDayData(storage, existingMidDay with { ActiveMusicTrackId = trackId, IsMusicPlaying = isPlaying });
        }
    }

    public void Clear(IStorageAdapter storage)
    {
        storage.Remove(GameConstants.SaveStorageKey);
        storage.Remove(GameConstants.MidDaySaveStorageKey);
    }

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

    public bool TryDeserializeMidDay(string? json, out MidDaySaveData? saveData)
    {
        saveData = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        MidDaySaveData? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize(json, SaveDataJsonContext.Default.MidDaySaveData);
        }
        catch (JsonException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }

        if (!IsValidMidDay(parsed))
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

        ApplyUnlockedMenuItems(data.UnlockedMenuItemIds, session);
        session.ResetForDay();
    }

    public void ApplyMidDayToSession(MidDaySaveData data, GameSessionState session)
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

        ApplyUnlockedMenuItems(data.UnlockedMenuItemIds, session);
        session.ResetForDay();

        // Khôi phục chính xác tiến trình giữa ngày (đồng hồ, doanh thu trong ngày, số khách/đơn đã phục vụ)
        session.TimeRemaining = data.IsInShop
            ? 0
            : Math.Clamp(data.TimeRemaining, 0, GameConstants.ServingDurationSeconds);
        session.DayRevenue = Math.Max(0, data.DayRevenue);
        session.CustomersServed = Math.Max(0, data.CustomersServed);
        session.OnlineOrdersCompleted = Math.Max(0, data.OnlineOrdersCompleted);
        session.CustomersLost = Math.Max(0, data.CustomersLost);
    }

    private static void ApplyUnlockedMenuItems(IReadOnlyList<string> unlockedMenuItemIds, GameSessionState session)
    {
        session.UnlockedMenuItemIds.Clear();
        session.UnlockedMenuItemIds.UnionWith(MenuCatalog.GetDefaultUnlockedIds());

        foreach (var id in unlockedMenuItemIds)
        {
            if (MenuCatalog.ContainsMenuItem(id))
            {
                session.UnlockedMenuItemIds.Add(id);
            }
        }
    }

    private static bool IsValid(SaveData? data) =>
        data is not null
        && AreCommonFieldsValid(
            data.Day,
            data.Money,
            data.Reputation,
            data.TotalCustomersServed,
            data.TotalOnlineOrdersCompleted,
            data.DrinkSpeedUpgradeLevel,
            data.SnackSpeedUpgradeLevel,
            data.PatienceUpgradeLevel,
            data.ShopExpansionLevel,
            data.UnlockedMenuItemIds);

    private static bool IsValidMidDay(MidDaySaveData? data) =>
        data is not null
        && !double.IsNaN(data.TimeRemaining)
        && !double.IsInfinity(data.TimeRemaining)
        && data.TimeRemaining >= 0
        && data.TimeRemaining <= GameConstants.ServingDurationSeconds
        && data.DayRevenue >= 0
        && data.CustomersServed >= 0
        && data.OnlineOrdersCompleted >= 0
        && data.CustomersLost >= 0
        && AreCommonFieldsValid(
            data.Day,
            data.Money,
            data.Reputation,
            data.TotalCustomersServed,
            data.TotalOnlineOrdersCompleted,
            data.DrinkSpeedUpgradeLevel,
            data.SnackSpeedUpgradeLevel,
            data.PatienceUpgradeLevel,
            data.ShopExpansionLevel,
            data.UnlockedMenuItemIds);

    private static bool AreCommonFieldsValid(
        int day,
        int money,
        int reputation,
        int totalCustomersServed,
        int totalOnlineOrdersCompleted,
        int drinkSpeedUpgradeLevel,
        int snackSpeedUpgradeLevel,
        int patienceUpgradeLevel,
        int shopExpansionLevel,
        List<string>? unlockedMenuItemIds)
    {
        if (day < GameConstants.InitialDay
            || money < 0
            || totalCustomersServed < 0
            || totalOnlineOrdersCompleted < 0)
        {
            return false;
        }

        if (reputation < 1 || reputation > GameConstants.MaxReputation)
        {
            return false;
        }

        if (!IsValidUpgradeLevel(UpgradeCatalog.DrinkSpeedId, drinkSpeedUpgradeLevel)
            || !IsValidUpgradeLevel(UpgradeCatalog.SnackSpeedId, snackSpeedUpgradeLevel)
            || !IsValidUpgradeLevel(UpgradeCatalog.PatienceId, patienceUpgradeLevel)
            || !IsValidUpgradeLevel(UpgradeCatalog.ShopExpansionId, shopExpansionLevel))
        {
            return false;
        }

        if (unlockedMenuItemIds is null || unlockedMenuItemIds.Count == 0)
        {
            return false;
        }

        var unlockedSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in unlockedMenuItemIds)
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
[JsonSerializable(typeof(MidDaySaveData))]
internal sealed partial class SaveDataJsonContext : JsonSerializerContext;
