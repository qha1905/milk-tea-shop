using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Dữ liệu phiên chơi hiện tại của quán (Ngày, Tiền, Reputation, đồng hồ Serving Phase, khách hàng).
/// </summary>
public sealed class GameSessionState
{
    public int Day { get; set; } = GameConstants.InitialDay;
    public int Money { get; set; }
    public int Reputation { get; set; } = GameConstants.MaxReputation;
    public int MaxReputation { get; set; } = GameConstants.MaxReputation;
    public double TimeRemaining { get; set; } = GameConstants.ServingDurationSeconds;

    public int DrinkSpeedUpgradeLevel { get; set; }
    public int SnackSpeedUpgradeLevel { get; set; }
    public int PatienceUpgradeLevel { get; set; }
    public int ShopExpansionLevel { get; set; }
    public int CustomersServed { get; set; }
    public int TotalCustomersServed { get; set; }
    public int OnlineOrdersCompleted { get; set; }
    public int TotalOnlineOrdersCompleted { get; set; }
    public int CustomersLost { get; set; }
    public int DayRevenue { get; set; }
    public bool IsMuted { get; set; }

    /// <summary>
    /// Tự xác nhận đơn khi khách gọi xong (dùng cho kiểm thử/trợ năng). Mặc định tắt: người chơi phải bấm Xác nhận đơn.
    /// </summary>
    public bool AutoConfirmOrders { get; set; }

    public string ActiveMusicTrackId { get; set; } = LofiMusicCatalog.DefaultTrackId;
    public bool IsMusicPlaying { get; set; } = true;

    public int ShopLevel => Math.Max(Day, 1 + TotalCustomersServed / 3);
    public int ActiveCustomerSlotCount =>
        Math.Clamp(GameConstants.BaseCustomerSlots + ShopExpansionLevel, GameConstants.BaseCustomerSlots, GameConstants.MaxCustomerSlots);
    public int DrinkCounterCapacity =>
        Math.Clamp(GameConstants.BaseDrinkCounterCapacity + ShopExpansionLevel, GameConstants.BaseDrinkCounterCapacity, GameConstants.MaxDrinkCounterCapacity);
    public int WarmingTrayCapacity =>
        Math.Clamp(GameConstants.BaseWarmingTrayCapacity + ShopExpansionLevel, GameConstants.BaseWarmingTrayCapacity, GameConstants.MaxWarmingTrayCapacity);
    public bool IsClosingTime => TimeRemaining <= 0;

    public HashSet<string> UnlockedMenuItemIds { get; } =
        new(MenuCatalog.GetDefaultUnlockedIds(), StringComparer.Ordinal);

    public CustomerState?[] CustomerSlots { get; } = new CustomerState?[GameConstants.MaxCustomerSlots];
    public double CustomerSpawnTimer { get; set; } = GameConstants.FirstCustomerSpawnDelaySeconds;
    public int NextOrderSequence { get; set; } = 1;

    public OnlineOrderState?[] OnlineOrderSlots { get; } = new OnlineOrderState?[GameConstants.MaxOnlineOrderSlots];
    public double OnlineOrderSpawnTimer { get; set; } = GameConstants.FirstOnlineOrderDelaySeconds;
    public int NextOnlineOrderSequence { get; set; } = 1;

    public double ElapsedVisualTime { get; set; }
    public DrinkStationState DrinkStation { get; } = new();
    public SnackStationState SnackStation { get; } = new();
    public ServingInteractionState ServingInteraction { get; } = new();
    public CashRegisterState CashRegister { get; } = new();
    public GuidedTutorialState GuidedTutorial { get; } = new();
    public TutorialVideoState TutorialVideo { get; } = new();
    public List<FloatingTextState> FloatingTexts { get; } = [];
    public List<CustomerFeedbackEntry> CustomerFeedbacks { get; } = [];
    public int NextFeedbackId { get; set; } = 1;
    public int UnreadFeedbackCount { get; set; }
    public int OrderListScrollOffset { get; set; }
    public int OnlineOrderScrollOffset { get; set; }
    public int FeedbackScrollOffset { get; set; }
    public string? LiveFeedbackBannerText { get; set; }
    public bool LiveFeedbackBannerIsRoast { get; set; }
    public double LiveFeedbackBannerTimer { get; set; }

    public void AddFeedback(CustomerFeedbackEntry entry)
    {
        CustomerFeedbacks.Insert(0, entry);
        if (CustomerFeedbacks.Count > 40)
        {
            CustomerFeedbacks.RemoveAt(CustomerFeedbacks.Count - 1);
        }

        UnreadFeedbackCount++;
        LiveFeedbackBannerText = $"{entry.CustomerName} ({entry.Rating}★): \"{entry.Comment}\"";
        LiveFeedbackBannerIsRoast = entry.IsAngryRoast;
        LiveFeedbackBannerTimer = entry.IsAngryRoast ? 4.2 : 2.8;
    }

    public bool IsKitchenBusy =>
        DrinkStation.IsBrewing || SnackStation.ActiveCookingCount > 0;

    public int ActiveOnlineOrderCount =>
        OnlineOrderSlots.Count(o => o is not null);

    public bool HasCustomerAtCashier =>
        CustomerSlots.Any(c => c is { Phase: CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter });

    public CustomerState? GetCustomerWaitingConfirmation() =>
        CustomerSlots.FirstOrDefault(c => c is { IsWaitingOrderConfirmation: true });

    public bool HasCustomerWaitingConfirmation =>
        GetCustomerWaitingConfirmation() is not null;

    public IReadOnlyList<CustomerState> GetActiveOrderQueue() =>
        CustomerSlots
            .Where(c => c is not null)
            .Select(c => c!)
            .OrderBy(c => c.OrderSequence)
            .ToList();

    public void SyncExpansionCapacities()
    {
        SnackStation.TrayCapacity = WarmingTrayCapacity;
    }

    public void ResetNewRun()
    {
        Day = GameConstants.InitialDay;
        Money = 0;
        MaxReputation = GameConstants.MaxReputation;
        Reputation = GameConstants.MaxReputation;
        DrinkSpeedUpgradeLevel = 0;
        SnackSpeedUpgradeLevel = 0;
        PatienceUpgradeLevel = 0;
        ShopExpansionLevel = 0;
        TotalCustomersServed = 0;
        TotalOnlineOrdersCompleted = 0;
        CustomerFeedbacks.Clear();
        NextFeedbackId = 1;
        UnreadFeedbackCount = 0;

        UnlockedMenuItemIds.Clear();
        UnlockedMenuItemIds.UnionWith(MenuCatalog.GetDefaultUnlockedIds());

        ResetForDay();
    }

    /// <summary>
    /// Xóa trạng thái chọn/kéo món đang hoạt động trên cả Drink Counter và Warming Tray.
    /// </summary>
    public void ClearActiveSelections()
    {
        ServingInteraction.Reset();
        DrinkStation.SelectedCounterSlot = null;
        SnackStation.SelectedTraySlot = null;
    }

    public string?[] GetTraySlots(ServingTrayKind kind) =>
        kind == ServingTrayKind.DrinkCounter
            ? DrinkStation.DrinkCounterSlots
            : SnackStation.WarmingTraySlots;

    public DrinkSize? GetTrayItemSize(ServingSlotRef slot) =>
        slot.Kind == ServingTrayKind.DrinkCounter
            ? DrinkStation.DrinkCounterSizes[slot.SlotIndex]
            : null;

    public void ClearTrayItem(ServingSlotRef slot)
    {
        GetTraySlots(slot.Kind)[slot.SlotIndex] = null;
        if (slot.Kind == ServingTrayKind.DrinkCounter)
        {
            DrinkStation.DrinkCounterSizes[slot.SlotIndex] = null;
        }
    }

    public void ResetForDay()
    {
        TimeRemaining = GameConstants.ServingDurationSeconds;
        CustomersServed = 0;
        OnlineOrdersCompleted = 0;
        CustomersLost = 0;
        DayRevenue = 0;
        Array.Clear(CustomerSlots);
        CustomerSpawnTimer = GameConstants.FirstCustomerSpawnDelaySeconds;
        NextOrderSequence = 1;
        Array.Clear(OnlineOrderSlots);
        OnlineOrderSpawnTimer = GameConstants.FirstOnlineOrderDelaySeconds;
        NextOnlineOrderSequence = 1;
        ElapsedVisualTime = 0;
        DrinkStation.Reset();
        SnackStation.Reset();
        SyncExpansionCapacities();
        ServingInteraction.Reset();
        CashRegister.Reset();
        GuidedTutorial.ResetInactive();
        FloatingTexts.Clear();
        OrderListScrollOffset = 0;
        OnlineOrderScrollOffset = 0;
        FeedbackScrollOffset = 0;
        LiveFeedbackBannerText = null;
        LiveFeedbackBannerTimer = 0;
    }
}
